using System;

namespace DinoRescue
{
    public sealed class GameSession
    {
        public readonly RunModel Run;
        public int BestTicks { get; private set; }
        public int BestBrood { get; private set; }
        public bool Muted { get; private set; }
        public bool SettingsChanged { get; private set; }
        public double MenuTime { get; private set; }
        public bool TouchHints { get; set; }
        private double remainder;

        public GameSession(Trail trail, int bestTicks = 0, int bestBrood = 0, bool muted = false)
        {
            Run = new RunModel(trail);
            BestTicks = Math.Max(0, bestTicks);
            BestBrood = Math.Max(0, Math.Min(3, bestBrood));
            Muted = muted;
        }

        public void Saved()
        {
            SettingsChanged = false;
        }

        public void ToggleSound()
        {
            Muted = !Muted;
            SettingsChanged = true;
        }

        public void Suspend()
        {
            Run.Pause();
            remainder = 0;
        }

        public void PauseOrResume()
        {
            switch (Run.Phase)
            {
                case RunPhase.Running:
                    Run.Pause();
                    break;
                case RunPhase.Paused:
                    Run.Resume();
                    break;
                case RunPhase.Sheltered:
                case RunPhase.OutOfTime:
                    Run.ReturnToMenu();
                    break;
            }
            remainder = 0;
        }

        public SoundCue Primary()
        {
            switch (Run.Phase)
            {
                case RunPhase.Running:
                    Run.QueueJump();
                    break;
                case RunPhase.Paused:
                    PauseOrResume();
                    break;
                default:
                    return Restart();
            }
            return SoundCue.None;
        }

        public SoundCue Restart()
        {
            Run.Start();
            remainder = 0;
            return SoundCue.Start;
        }

        public SoundCue Pointer(float x, float y)
        {
            switch (Run.Phase)
            {
                case RunPhase.Menu:
                    if (TrailView.MenuSound.Contains(x, y))
                    {
                        ToggleSound();
                        return SoundCue.None;
                    }
                    if (TrailView.StartBox.Contains(x, y))
                        return Primary();
                    break;
                case RunPhase.Running:
                    if (TrailView.PauseBox.Contains(x, y))
                        PauseOrResume();
                    else
                        Run.QueueJump();
                    break;
                case RunPhase.Paused:
                    if (TrailView.MenuSound.Contains(x, y))
                        ToggleSound();
                    else if (TrailView.ActionBox.Contains(x, y))
                        PauseOrResume();
                    else if (TrailView.SecondBox.Contains(x, y))
                        return Restart();
                    break;
                default:
                    x -= TrailView.PanelOffset(Run.Phase);
                    if (TrailView.ActionBox.Contains(x, y))
                        return Restart();
                    if (TrailView.SecondBox.Contains(x, y))
                        Run.ReturnToMenu();
                    break;
            }
            return SoundCue.None;
        }

        public SoundCue Advance(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                return SoundCue.None;
            if (Run.Phase == RunPhase.Menu)
            {
                MenuTime = (MenuTime + seconds) % 3600;
                return SoundCue.None;
            }
            if (Run.Phase != RunPhase.Running)
                return SoundCue.None;
            remainder += Math.Min(300, seconds);
            SoundCue cues = SoundCue.None;
            while (remainder + 1e-10 >= 1.0 / RunModel.Hz && Run.Phase == RunPhase.Running)
            {
                remainder -= 1.0 / RunModel.Hz;
                cues |= Run.Step();
            }
            if (
                Run.Phase == RunPhase.Sheltered
                && ((BestTicks == 0 || Run.Ticks < BestTicks) || Run.Rescues > BestBrood)
            )
            {
                BestTicks = BestTicks == 0 ? Run.Ticks : Math.Min(BestTicks, Run.Ticks);
                BestBrood = Math.Max(BestBrood, Run.Rescues);
                SettingsChanged = true;
            }
            return cues;
        }
    }
}
