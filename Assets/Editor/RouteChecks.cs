using System;

namespace DinoRescue.EditorTools
{
    // This runs the same simulation as the player. It needs neither a scene nor a graphics device.
    public static class RouteChecks
    {
        public static string Verify(Trail trail)
        {
            int combinations = 0;
            var session = new GameSession(trail);
            foreach (int fps in new[] { 24, 30, 60, 120, 144 })
            foreach (double lead in new[] { 1.8, 2.0, 2.3 })
            {
                session.Restart();
                int queuedAt = -1;
                RunModel runner = session.Run;
                while (runner.Phase == RunPhase.Running)
                {
                    int index = runner.NextItem;
                    if (
                        index != queuedAt
                        && index < trail.Items.Length
                        && trail.Items[index].X - runner.X <= lead
                    )
                    {
                        session.Primary();
                        queuedAt = index;
                    }
                    session.Advance(1.0 / fps);
                    if (runner.Hits > 0)
                        throw new InvalidOperationException(
                            $"Jump failed near {runner.X:F1} m at {fps} FPS with {lead} m of lead."
                        );
                }
                if (runner.Phase != RunPhase.Sheltered || runner.Rescues != trail.Nests.Length)
                    throw new InvalidOperationException(
                        $"Cave or hatchling missed at {fps} FPS with {lead} m of lead."
                    );
                combinations++;
            }
            string elapsed = TrailView.Clock((session.Run.Ticks + RunModel.Hz - 1) / RunModel.Hz);
            session.Restart();
            session.Advance(RunModel.Limit / (double)RunModel.Hz);
            if (session.Run.Phase != RunPhase.OutOfTime)
                throw new InvalidOperationException(
                    "The cave can be reached without jumping. Check the route and stumble duration."
                );
            return $"{trail.Items.Length - trail.Nests.Length} obstacles and {trail.Nests.Length} rescues cleared in {elapsed}.\n{combinations} frame rate and jump timing combinations passed.\nA run without jumps timed out.";
        }
    }
}
