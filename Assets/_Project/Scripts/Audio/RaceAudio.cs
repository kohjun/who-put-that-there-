using UnityEngine;

namespace WhoPutThatThere
{
    // 로컬 화면이 받은 확정 상태를 비교한다. 재예측 도중에는 효과음을 발생시키지 않는다.
    [DisallowMultipleComponent]
    public sealed class RaceAudio : MonoBehaviour
    {
        private SoloTrial trial;
        private LocalMultiplayer multiplayer;
        private AudioSource speaker;
        private AudioClip[] clips;
        private RoomState phase;
        private int raceId, falls, warps, countdown, placed;
        private bool grounded, diving, stunned, finished, eliminated, tracking;
        private float lastVertical;
        private float nextAction;

        public void Configure(SoloTrial source)
        {
            trial = source;
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.spatialBlend = 0;
            var kinds = (SoundCue[])System.Enum.GetValues(typeof(SoundCue));
            clips = new AudioClip[kinds.Length];
            foreach (var cue in kinds)
            {
                var pcm = EffectSamples.Create(cue);
                var clip = AudioClip.Create(cue.ToString(), pcm.Length, 1, EffectSamples.Rate, false);
                clip.SetData(pcm, 0);
                clips[(int)cue] = clip;
            }
        }

        private void Play(SoundCue cue)
        {
            if (Application.isFocused && AudioListener.volume > 0f)
                speaker.PlayOneShot(clips[(int)cue]);
        }

        private void LateUpdate()
        {
            if (!trial || !trial.Runner || !speaker) return;
            if (trial.enabled)
            {
                if (phase != RoomState.Menu || raceId != 0) ResetRace(RoomState.Menu, 0);
                TrackRunner(trial.Clock.State == TrialClock.Stage.Finished, false, trial.Clock.Falls, 0);
                return;
            }
            if (!multiplayer) multiplayer = GetComponent<LocalMultiplayer>();
            if (!multiplayer) return;
            var room = multiplayer.Room;
            // 마지막 설치 승인은 카운트다운 패킷과 같은 프레임에 올 수 있다.
            if (phase == RoomState.Building && room.RaceId == raceId)
            {
                for (; placed < room.Devices.Count; placed++)
                    if (room.Devices[placed].Owner == room.LocalSlot) Play(SoundCue.Lock);
            }
            if (room.RaceId != raceId || phase != room.State)
            {
                if (room.State == RoomState.Racing) Play(SoundCue.Start);
                if (room.State == RoomState.RoundResult || room.State == RoomState.FinalResult) Play(SoundCue.Result);
                ResetRace(room.State, room.RaceId);
                placed = room.Devices.Count;
            }
            if (room.LocalSlot < 0) return;
            var local = room.Players[room.LocalSlot];
            if (phase == RoomState.Countdown)
            {
                int seconds = Mathf.CeilToInt((float)room.Remaining);
                if (seconds > 0 && countdown != seconds) Play(SoundCue.Count);
                countdown = seconds;
            }
            if (phase == RoomState.Racing && local != null)
                TrackRunner(local.FinishPlace > 0, local.Eliminated, local.Falls, local.Warps);
        }

        private void ResetRace(RoomState state, int id)
        {
            phase = state;
            raceId = id;
            finished = eliminated = tracking = false;
            falls = warps = countdown = 0;
            nextAction = 0;
        }

        private void TrackRunner(bool done, bool outOfRace, int drops, int teleports)
        {
            var motor = trial.Runner;
            if (done && !finished) Play(SoundCue.Finish);
            else if ((outOfRace && !eliminated) || drops > falls) Play(SoundCue.Fall);
            else if (!done && !outOfRace && teleports > warps) Play(SoundCue.Portal);
            else if (tracking && !done && !outOfRace)
            {
                if (!stunned && motor.IsStunned) Play(SoundCue.Impact);
                else if (Time.unscaledTime >= nextAction)
                {
                    SoundCue? cue = null;
                    if (motor.IsDiving && !diving) cue = SoundCue.Dive;
                    else if (grounded && !motor.IsGrounded && motor.Velocity.y > 1f)
                        cue = motor.Velocity.y > 10f ? SoundCue.Spring : SoundCue.Jump;
                    else if (!grounded && motor.IsGrounded && lastVertical < -2) cue = SoundCue.Land;
                    if (cue.HasValue)
                    {
                        Play(cue.Value);
                        nextAction = Time.unscaledTime + .075f;
                    }
                }
            }

            tracking = true;
            finished = done;
            eliminated = outOfRace;
            falls = drops;
            warps = teleports;
            grounded = motor.IsGrounded;
            diving = motor.IsDiving;
            stunned = motor.IsStunned;
            lastVertical = motor.Velocity.y;
        }

        private void OnDestroy()
        {
            if (clips == null) return;
            foreach (var clip in clips)
                if (clip) Destroy(clip);
        }
    }
}
