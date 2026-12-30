using System;
using Ahoy.Net;
using UnityEngine;

// Who has whom on their shoulders: both PCs always come to agree, whoever asks and whoever lets go, on any line.
static partial class NetTests
{
    static void Lifting()
    {
        foreach (var sky in Weather.All)
        {
            string who = sky.Name; var c = new Crewed(21, sky); double wait = 1 + sky.Delay * 4 + sky.Loss * 10; var at = new Vector3(900f, 3f, -700f); var hostAt = at; var guestAt = at + Vector3.right; bool hostWet = false, guestRaft = false, hostSpeaks = true;
            void For(double s, Action each = null) => c.For(s, () => { if (hostSpeaks) c.A.ShowCaptain(new CaptainState { Pos = hostAt, InWater = hostWet }); c.B.ShowCaptain(new CaptainState { Pos = guestAt, OnRaft = guestRaft }); each?.Invoke(); });
            bool Both(LiftKind k, int by) => c.A.Lift.Kind == k && c.B.Lift.Kind == k && (k == LiftKind.None || c.A.Lift.By == by && c.B.Lift.By == by && c.A.Lift.Number == c.B.Lift.Number);
            For(wait); c.A.AskLift(LiftKind.Shoulders); Check(c.A.Lift.On && c.A.Lift.By == 0, "the host has hold at once, " + who); For(wait); Check(Both(LiftKind.Shoulders, 0), "and the guest knows, " + who);
            c.B.AskLift(LiftKind.Shoulders); For(wait); Check(Both(LiftKind.Shoulders, 0), "one at a time, " + who);
            c.B.EndLift(); Check(!c.B.Lift.On && c.B.LiftEndedHere, "whoever is up there gets down at once, " + who); For(wait); Check(Both(LiftKind.None, 0) && !c.A.LiftEndedHere, "and both know who ended it, " + who);
            c.B.AskLift(LiftKind.Shoulders); Check(!c.B.Lift.On, "the guest waits to hear, " + who); For(wait); Check(Both(LiftKind.Shoulders, 1), "the guest below, " + who); c.A.EndLift(); For(wait); Check(Both(LiftKind.None, 0) && !c.B.LiftEndedHere, "the host lets go, " + who);
            // Both at once, over and over, letting go at any moment.
            var rng = new System.Random(5); for (int i = 0; i < 60; i++) { if (rng.Next(2) == 0) c.A.AskLift(LiftKind.Shoulders); if (rng.Next(2) == 0) c.B.AskLift(LiftKind.Shoulders); For(rng.NextDouble() * 0.3); if (rng.Next(2) == 0) c.A.EndLift(); if (rng.Next(2) == 0) c.B.EndLift(); For(rng.NextDouble() * 0.2); }
            For(wait * 2); Check(c.A.Lift.On == c.B.Lift.On && (!c.A.Lift.On || Both(LiftKind.Shoulders, c.A.Lift.By)), $"however it was fought over they agree, {who}: {c.A.Lift.Kind} {c.A.Lift.By} / {c.B.Lift.Kind} {c.B.Lift.By}"); c.A.EndLift(); For(wait);
            // An old letting go mustn't end a new one.
            c.A.AskLift(LiftKind.Shoulders); For(wait); c.B.EndLift(); c.A.EndLift(); c.A.AskLift(LiftKind.Shoulders); For(wait); Check(Both(LiftKind.Shoulders, 0), "a late word about the last one leaves this one be, " + who); c.A.EndLift(); For(wait);
            // What makes no sense isn't done.
            guestAt = at + Vector3.right * 9f; For(wait); c.A.AskLift(LiftKind.Shoulders); c.B.AskLift(LiftKind.Shoulders); For(wait); Check(Both(LiftKind.None, 0), "not from nine metres off, " + who); guestAt = at + Vector3.right;
            hostWet = true; For(wait); c.A.AskLift(LiftKind.Shoulders); c.B.AskLift(LiftKind.Shoulders); For(wait); Check(Both(LiftKind.None, 0), "not in the water, " + who); hostWet = false; guestRaft = true; For(wait); c.B.AskLift(LiftKind.Shoulders); For(wait); Check(Both(LiftKind.None, 0), "not on the raft, " + who); guestRaft = false; For(wait);
            c.B.AskLift(LiftKind.Pull, guestAt); For(wait); Check(Both(LiftKind.None, 0), "nobody is pulled up from beside, " + who); guestAt = at + new Vector3(1f, 3f, 0f); For(wait); c.B.AskLift(LiftKind.Pull, at + Vector3.up * 40f); For(wait); Check(Both(LiftKind.None, 0), "nor to just anywhere, " + who);
            c.B.AskLift(LiftKind.Pull, guestAt - Vector3.right * 0.5f); For(wait); Check(Both(LiftKind.Pull, 1) && (c.A.Lift.To - guestAt).magnitude < 0.51f, "up to where they stand, " + who); c.A.EndLift(); For(wait); Check(Both(LiftKind.None, 0), "and up, " + who); guestAt = at + Vector3.right; For(wait);
            // The line goes quiet: over on both sides, within the time, and it stays over.
            c.A.AskLift(LiftKind.Shoulders); For(wait); c.Net.Cut = true; For(Session.LiftQuiet + 0.4); Check(!c.A.Lift.On && !c.B.Lift.On, "a line gone quiet ends it on both, " + who); c.Net.Cut = false; For(wait * 2); Check(Both(LiftKind.None, 0), "and it stays ended, " + who);
            // Leaving, coming back, the menu.
            c.B.AskLift(LiftKind.Shoulders); For(wait); Check(Both(LiftKind.Shoulders, 1), "up once more, " + who); c.B.Leave(); For(1 + sky.Delay * 2); Check(!c.A.Lift.On, "whoever leaves lets go of their friend, " + who); c.Join(); For(5 + sky.Loss * 10); Check(Both(LiftKind.None, 0), "and comes back to nobody, " + who);
            c.A.AskLift(LiftKind.Shoulders); For(wait); Check(Both(LiftKind.Shoulders, 0), "and up again, " + who); c.A.SetStage(Stage.Lobby); For(wait); Check(Both(LiftKind.None, 0), "not at the menu, " + who); c.A.AskLift(LiftKind.Shoulders); c.B.AskLift(LiftKind.Shoulders); For(wait); Check(Both(LiftKind.None, 0), "nor can they there, " + who);
            Check(c.A.BadMessages == 0 && c.B.BadMessages == 0, "nothing said was nonsense about lifting, " + who);
        }
    }
}
