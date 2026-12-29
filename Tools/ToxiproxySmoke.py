"""RunRoomSmoke.sh가 컴파일한 대전 검사로 로컬 TCP 지연을 시험한다."""
import argparse
import hashlib
import http.client
import json
from pathlib import Path
import re
import socket
import subprocess
import tempfile
import time


# https://github.com/Shopify/toxiproxy/releases/tag/v2.13.0 의 Linux amd64 서버
SHA256 = "bf529e8bb9a05cd293f45a3f1d0aa66ff9469680dcdca7e0ebeae21f1b83de89"
LOOPBACK = "127.0.0.1"
# 프로세스 수, 편도 지연(ms), 변동 폭(ms)
CASES = [(2, 50, 0), (2, 100, 0), (2, 100, 20), (16, 50, 10)]


def free_port():
    with socket.socket() as listener:
        listener.bind((LOOPBACK, 0))
        return listener.getsockname()[1]


def request(port, path, payload=None):
    client = http.client.HTTPConnection(LOOPBACK, port, timeout=3)
    try:
        body = json.dumps(payload) if payload is not None else None
        client.request("POST" if body else "GET", path, body, {"Content-Type": "application/json"})
        response = client.getresponse()
        data = response.read()
        if response.status not in (200, 201):
            raise RuntimeError(f"Toxiproxy 설정 실패 · HTTP {response.status} · {data!r}")
        return json.loads(data)
    finally:
        client.close()


def configure(port, upstream, latency, jitter):
    # Toxiproxy의 기본 지연은 단방향이다. 양쪽 전송 경로를 따로 지정하고 검증한다.
    proxy = request(port, "/proxies", {"name": "wptt", "listen": f"{LOOPBACK}:0",
                                      "upstream": f"{LOOPBACK}:{upstream}", "enabled": True})
    path = "/proxies/wptt/toxics"
    settings = {"latency": latency, "jitter": jitter}
    for stream in ("upstream", "downstream"):
        request(port, path, {"name": stream, "stream": stream, "type": "latency", "attributes": settings})
    actual = request(port, path)
    if len(actual) != 2 or {item["stream"] for item in actual} != {"upstream", "downstream"} or any(
        item["type"] != "latency" or item["attributes"] != settings for item in actual
    ):
        raise RuntimeError("양방향 지연 설정 불일치")
    return proxy["listen"].rsplit(":", 1)[1]


def run(server, launch, mode, marker, count, latency, jitter):
    print(f"{mode} 모의 대전 · {count}개 프로세스 · 편도 {latency}ms · 변동 {jitter}ms", flush=True)
    api_port = free_port()
    processes = []
    try:
        api = subprocess.Popen([server, "-host", LOOPBACK, "-port", str(api_port), "-seed", "78"],
                               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        processes.append(api)
        host = subprocess.Popen([*launch, str(count), "0", str(marker), mode],
                                stdout=subprocess.PIPE, text=True)
        processes.append(host)
        deadline = time.monotonic() + 5
        while time.monotonic() < deadline:
            if host.poll() is not None or api.poll() is not None:
                raise RuntimeError("방 또는 Toxiproxy 서버 시작 실패")
            if marker.is_file() and marker.stat().st_size:
                try:
                    request(api_port, "/proxies")
                    break
                except ConnectionRefusedError:
                    pass
            time.sleep(0.02)
        else:
            raise RuntimeError("방 및 Toxiproxy 준비 5초 초과")
        port = configure(api_port, int(marker.read_text()), latency, jitter)
        for i in range(1, count):
            processes.append(subprocess.Popen([*launch, str(count), str(i), port, mode],
                                              stdout=subprocess.PIPE, text=True))
        deadline = time.monotonic() + 90
        winners = set()
        slots = set()
        for player in processes[1:]:
            output = player.communicate(timeout=max(0, deadline - time.monotonic()))[0]
            if player.returncode:
                raise RuntimeError(f"프로세스 {player.pid} 대전 실패 · 종료 코드 {player.returncode}")
            if mode == "credits":
                result = re.search(rf"설치 코인 대전 통과 · 슬롯 (\d+) · 3라운드 · 장치 {count * 12}개 · 재도전과 타격 정산", output)
                if not result:
                    raise RuntimeError(f"프로세스 {player.pid} 설치 코인 정산 누락")
                slots.add(int(result.group(1)))
            else:
                winner = re.search(r"1위 슬롯 (\d+ \d+점) · 재대전·복귀", output)
                if not winner:
                    raise RuntimeError(f"프로세스 {player.pid} 클래식 정산 누락")
                winners.add(winner.group(1))
        if mode == "credits":
            if slots != set(range(count)):
                raise RuntimeError(f"참가 슬롯 불일치 · {slots}")
            print(f"{count}/{count} 통과 · 장치 {count * 12}개 · 3라운드와 재도전·타격 정산·복귀", flush=True)
        else:
            if len(winners) != 1:
                raise RuntimeError(f"최종 결과 불일치 · {winners}")
            print(f"{count}/{count} 통과 · 1위 슬롯 {winners.pop()} · 5라운드와 재대전·복귀", flush=True)
    finally:
        for process in reversed(processes):
            if process.poll() is None:
                process.terminate()
                try:
                    process.wait(timeout=2)
                except subprocess.TimeoutExpired:
                    process.kill()
                    process.wait()
            if process.stdout:
                process.stdout.close()


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("server", type=Path)
    parser.add_argument("--mode", choices=("match", "credits"), default="match")
    parser.add_argument("launch", nargs="+")
    args = parser.parse_args()
    server = args.server
    if hashlib.sha256(server.read_bytes()).hexdigest() != SHA256:
        raise SystemExit("Toxiproxy 2.13.0 Linux amd64 SHA-256 불일치")
    print("Toxiproxy · 로컬 TCP 지연 시험 · 시험용 좌표와 가속 시계 · UGS·Relay·Unity 물리 미사용")
    with tempfile.TemporaryDirectory() as folder:
        for i, case in enumerate(CASES):
            run(server, args.launch, args.mode, Path(folder) / str(i), *case)
