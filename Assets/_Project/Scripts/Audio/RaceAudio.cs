using UnityEngine;

namespace WhoPutThatThere
{
    // 로컬 동작음과 호스트 판정음을 분리해 예측을 되감을 때 장치 소리가 중복되지 않게 한다.
    [DisallowMultipleComponent]
    public sealed class RaceAudio : MonoBehaviour
    {
        private struct Runner
        {
            public bool Tracking, Done;
            public int Falls, Warps, Respawns, Hits;
            public float Travel, Next, ReturnAt;
            public RunnerPose Previous;
            public TileKind Trap;
            public TrapContact Contact;
        }

        private SoloTrial trial;
        private LocalMultiplayer multiplayer;
        private SfxVoices voices;
        private SfxBank bank;
        private readonly TransitSound transit = new TransitSound();
        private readonly DeviceSound devices = new DeviceSound();
        private readonly Runner[] runners = new Runner[RoomSession.Capacity];
        private RoomState phase;
        private int raceId, countdown, placed, tiles;
        private bool solo;

        public void Configure(SoloTrial source)
        {
            trial = source;
            bank ??= new SfxBank();
            voices ??= new SfxVoices();
            ResetRace(RoomState.Menu, 0);
        }

        public void Select() => voices?.Play(bank.Cue(Accent.Select), SoundPriority.Personal, .43f, null, .04f);
        internal void Rotate() => voices?.Play(bank.Cue(Accent.Rotate), SoundPriority.Personal, .47f, null, .05f);

        internal void PlayAward(CeremonyCue cue, float gain)
        {
            if (isActiveAndEnabled) voices?.Play(bank.Cue(cue), SoundPriority.Personal, gain);
        }

        private void Alert(SoundCue cue) => voices.Play(bank.Cue(cue), SoundPriority.Alert, .85f);

        private void LateUpdate()
        {
            if (!trial || !trial.Runner || voices == null) return;
            voices.Mix();
            if (solo != trial.enabled)
            {
                ResetRace(RoomState.Menu, 0);
                solo = trial.enabled;
            }
            if (solo)
            {
                Track(0, true, true, null, trial.Runner.CapturePose(), null);
                return;
            }
            if (!multiplayer) multiplayer = GetComponent<LocalMultiplayer>();
            if (!multiplayer) return;
            var room = multiplayer.Room;
            int tileCount = room.Layout?.Tiles.Count ?? 0;
            if (phase == RoomState.Building && room.RaceId == raceId &&
                room.State is RoomState.Building or RoomState.Countdown or RoomState.Racing)
                Edits(room, tileCount);
            tiles = tileCount;
            placed = room.Devices.Count;
            if (room.RaceId != raceId || phase != room.State)
            {
                if (room.State == RoomState.Racing) Alert(SoundCue.Start);
                if (room.State is RoomState.RoundResult or RoomState.FinalResult)
                {
                    // 마지막 주자의 도착과 정산이 같은 패킷일 수 있다.
                    int id = room.LocalSlot;
                    bool finish = phase == RoomState.Racing && id >= 0 && !runners[id].Done &&
                                  room.Players[id]?.FinishPlace > 0;
                    Alert(finish ? SoundCue.Finish : SoundCue.Result);
                }
                ResetRace(room.State, room.RaceId);
            }
            if (room.LocalSlot < 0) return;
            if (phase == RoomState.Countdown)
            {
                int seconds = Mathf.CeilToInt((float)room.Remaining);
                if (seconds > 0 && countdown != seconds) Alert(SoundCue.Count);
                countdown = seconds;
            }
            if (phase != RoomState.Racing) return;
            int focus = multiplayer.Spectating >= 0 ? multiplayer.Spectating : room.LocalSlot;
            if (room.Players[focus] == null) focus = room.LocalSlot;
            var target = multiplayer.Runner(focus);
            Vector3 eye = target ? target.position : trial.Runner.transform.position;
            // 용암은 같은 패킷에서 출발점으로 복귀하므로 직전 발 위치도 함께 넘긴다.
            ref var observer = ref runners[focus];
            Vector3? previousFeet = observer.Tracking && room.Players[focus]?.Falls > observer.Falls
                ? PlayerMotor.ToUnity(observer.Previous.Position) : null;
            devices.Nearby(room, eye, previousFeet, bank, voices);
            transit.Nearby(room.Layout, multiplayer.DeviceTick, eye, bank, voices, room.MachineClock);
            for (int i = 0; i < RoomSession.Capacity; ++i)
            {
                var player = room.Players[i];
                if (player == null) continue;
                bool own = i == room.LocalSlot;
                var pose = own ? trial.Runner.CapturePose() : player.Pose;
                bool near = (PlayerMotor.ToUnity(pose.Position) - eye).sqrMagnitude <= 16f * 16f;
                // 관전하려고 대상을 바꿀 때 지나간 사건이 재생되지 않도록 전원 기록한다.
                Track(i, i == focus || own, near, player, pose, devices.Hit(room, i));
            }
        }

        private void Edits(RoomSession room, int tileCount)
        {
            if (room.IsLab && (room.Devices.Count < placed || tileCount < tiles))
            {
                voices.Play(bank.Cue(Accent.Remove), SoundPriority.Personal, .54f, null, .05f);
                return;
            }
            bool added = room.IsLab && tileCount > tiles;
            for (int i = placed; !added && i < room.Devices.Count; ++i)
                added = room.IsLab || room.Devices[i].Owner == room.LocalSlot;
            if (added) voices.Play(bank.Cue(SoundCue.Lock), SoundPriority.Personal, .6f, null, .04f);
        }

        private void ResetRace(RoomState state, int id)
        {
            phase = state;
            raceId = id;
            countdown = 0;
            System.Array.Clear(runners, 0, runners.Length);
            devices.Clear();
            transit.Clear();
        }

        internal static SoundCue? Motion(in RunnerPose before, in RunnerPose pose, bool practice)
        {
            if (pose.Stun > 0) return practice && before.Stun <= 0 ? SoundCue.Impact : null;
            if (pose.Dive > 0 && before.Dive <= 0) return SoundCue.Dive;
            if (!pose.Grounded && pose.Velocity.Y > 1f &&
                (before.Grounded || (!before.AirJumpUsed && pose.AirJumpUsed)))
                return practice && pose.Velocity.Y > 10f ? SoundCue.Spring : SoundCue.Jump;
            if (!before.Grounded && pose.Grounded && before.Velocity.Y < -2f) return SoundCue.Land;
            return null;
        }

        // 예측된 모터의 해제 시점은 보정 때 달라질 수 있다. 접촉과 방울 터짐은 호스트 변화만 쓴다.
        internal static AudioClip TrapTransition(SfxBank sounds, TileKind before, TileKind current)
        {
            if (current == before) return null;
            return current switch
            {
                TileKind.Taffy => sounds.Device(DeviceKind.StickyFloor),
                TileKind.ClockLock => sounds.Cue(TransitCue.GearLatch),
                TileKind.Bubble => sounds.Cue(SoundCue.Portal),
                TileKind.Neon => sounds.Device(DeviceKind.ElectricFloor),
                TileKind.Jet => sounds.Device(DeviceKind.Fan),
                TileKind.Magnet => sounds.Device(DeviceKind.BlackHole),
                TileKind.Downdraft => sounds.Cue(Accent.Whoosh),
                TileKind.Geyser => sounds.Cue(TransitCue.SteamBrake),
                TileKind.Popcorn => sounds.Cue(SoundCue.Spring),
                TileKind.Vortex => sounds.Device(DeviceKind.Turntable),
                TileKind.Switch => sounds.Cue(TransitCue.RailJoint),
                TileKind.Wreck => sounds.Cue(TransitCue.FacadeBreak),
                _ => before == TileKind.Bubble ? sounds.Cue(Accent.Remove) : null
            };
        }

        // 같은 기록이 여러 스냅샷과 그 사이의 렌더 프레임에 걸쳐 남아 있어도 한 번만 울린다.
        internal static AudioClip ActionCue(SfxBank sounds, in TrapContact previous, in TrapContact current)
        {
            if (current.Ticks <= TrapInteraction.SignalTicks / 2) return null;
            if (current.Ticks <= previous.Ticks && current.Shove == previous.Shove &&
                current.Actor == previous.Actor && current.Trap == previous.Trap) return null;
            return current.Shove ? sounds.Device(DeviceKind.Punch) : sounds.Device(DeviceKind.SpeedPad);
        }

        private void Track(int slot, bool primary, bool near, RoomPlayer player, in RunnerPose pose, DeviceKind? hit)
        {
            ref Runner r = ref runners[slot];
            float now = Time.unscaledTime;
            var trap = player != null && player.Pose.TrapTicks > 0 ? player.Pose.Trap : default;
            bool done = player?.Done ?? trial.Clock.State == TrialClock.Stage.Finished;
            int falls = player?.Falls ?? trial.Clock.Falls;
            int returns = player?.Respawns ?? falls;
            int portals = player?.Warps ?? 0;
            int points = player?.HitPoints ?? 0;
            var action = player?.Contact ?? default;
            bool local = solo || slot == multiplayer.Room.LocalSlot;
            Vector3? at = primary ? null : PlayerMotor.ToUnity(pose.Position);
            var priority = primary ? SoundPriority.Personal : SoundPriority.Nearby;
            float level = primary ? .72f : .32f;

            if (local && points > r.Hits) voices.Play(bank.Cue(Accent.Score), SoundPriority.Personal, .54f);
            if (local && done && !r.Done) Alert(player?.Eliminated == true ? SoundCue.Fall : SoundCue.Finish);
            if (!done && (returns > r.Respawns || falls > r.Falls))
            {
                if (primary && falls > r.Falls) Alert(SoundCue.Fall);
                if (primary) r.ReturnAt = now + .18f;
                r.Travel = 0;
            }
            else if (!done && (primary || near))
            {
                if (r.ReturnAt > 0 && now >= r.ReturnAt && now - r.ReturnAt < .25f)
                    voices.Play(bank.Cue(Accent.Respawn), priority, level, at);
                if (action.Ticks > 0 && portals == r.Warps)
                {
                    var cue = ActionCue(bank, r.Contact, action);
                    bool actor = action.Actor == multiplayer.Room.LocalSlot;
                    if (cue) voices.Play(cue, actor ? SoundPriority.Personal : priority, actor ? .72f : level, actor ? null : at, .035f);
                }
                if (r.Trap != trap && portals == r.Warps)
                {
                    var cue = TrapTransition(bank, r.Trap, trap);
                    if (cue) voices.Play(cue, priority, level, at, .035f);
                }
                if (hit.HasValue)
                {
                    bool impact = primary && FactoryHazards.Strikes(hit.Value);
                    voices.Play(bank.Device(hit.Value), impact ? SoundPriority.Alert : priority, level, at, .045f);
                }
                else if (portals > r.Warps) voices.Play(bank.Cue(SoundCue.Portal), priority, level, at);
                else if (r.Tracking && now >= r.Next && r.Trap == trap)
                {
                    var cue = Motion(r.Previous, pose, solo);
                    if (cue.HasValue)
                    {
                        if (cue.Value == SoundCue.Land)
                        {
                            float force = RunnerMotion.Touchdown(r.Previous);
                            if (force > .48f)
                                voices.Play(bank.Cue(TransitCue.HeavyTouchdown), priority, level * force, at, .037f);
                            level *= Mathf.Lerp(.56f, .95f, Mathf.Clamp01(force * 2));
                        }
                        voices.Play(bank.Cue(cue.Value), priority, level, at, .055f);
                        r.Next = now + .075f;
                        r.Travel = 0;
                    }
                    else if (pose.Grounded && pose.Planar.LengthSquared() > 2f && pose.Dive <= 0 && pose.Stun <= 0)
                    {
                        var step = pose.Position - r.Previous.Position;
                        step.Y = 0;
                        r.Travel += Mathf.Min(step.Length(), 1.6f);
                        if (r.Travel >= 1.72f)
                        {
                            r.Travel = 0;
                            voices.Play(bank.Cue(Accent.Step), primary ? priority : SoundPriority.Step,
                                primary ? .39f : .14f, at, .075f);
                        }
                    }
                    else r.Travel = 0;
                }
            }
            if (now >= r.ReturnAt || done) r.ReturnAt = 0;
            r.Tracking = !done;
            r.Done = done;
            r.Falls = falls;
            r.Respawns = returns;
            r.Warps = portals;
            r.Hits = points;
            r.Trap = trap;
            r.Contact = action;
            r.Previous = pose;
        }

        private void OnDisable()
        {
            voices?.Stop();
            ResetRace(RoomState.Menu, 0);
        }

        private void OnDestroy()
        {
            voices?.Dispose();
            bank?.Dispose();
        }
    }
}
