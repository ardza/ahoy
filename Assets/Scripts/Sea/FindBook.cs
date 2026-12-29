namespace Ahoy.AtSea
{
    /// <summary>
    /// The case for and against each find. Basic is what anyone would try on sight, and it always works. Better ways are never told to the
    /// player: Clue is what they can see or hear that hints at one. docs/open-sea.md prints the same table for people.
    /// </summary>
    public sealed class FindEntry
    {
        public FindKind Kind; public string From, Why, WhyNot, Basic, BestItem; public string[] Better, Clue;
    }

    public static class FindBook
    {
        static FindEntry E(FindKind k, string from, string why, string not, string basic, string item, string[] better, string[] clue) =>
            new FindEntry { Kind = k, From = from, Why = why, WhyNot = not, Basic = basic, BestItem = item, Better = better, Clue = clue };
        static string[] L(params string[] s) => s;

        public static readonly FindEntry[] All =
        {
            E(FindKind.Leavings, "Dark dots on the swell and a scrap of your own sail", "Casks, planks and things you left on the ship", "Swimming brings the shark; every plank is weight",
                "Paddle alongside and reach, or swim and tow one back", "rope", L("Lasso them, hauling only on the slack of the swell"), L("The line creaks and goes taut as the swell pulls")),
            E(FindKind.Wreck, "A stern or a mast leaning out of the water", "First your own cabin with what sank still in it, then other ships the Bell took", "One breath at a time, and she settles with every dive",
                "Swim in, feel about, come back out", "rope",
                L("Tie on a rope and follow it out", "Bring a lantern: it finds things, and trapped air", "In the hen boat, breathe where the hen is", "In the candle ship, a flint lights the whole cabin"),
                L("Silt closes behind you as you search", "Silver light wobbling on the ceiling", "Clucking from under the water", "Hundreds of candles bobbing against the ceiling")),
            E(FindKind.SaintOrla, "A black hull, upright, with nothing growing on it", "Doc's old ship. His surgery is dry, and shut", "Forcing the door hurts and takes time",
                "Put your shoulder to it", "hammer", L("Draw the nails with the hammer, on the beat", "Lever it with the oar", "Blow it open and lose what was glass"),
                L("Nail points come through on your side", "A gap at the hinge, an oar's width across", "Bottles clink when you hit it")),
            E(FindKind.SmallIsland, "One of four outlines: thimble, claw, two humps, stack", "Water, fruit, timber, and one thing worth the climb", "A reef, the tide, and whoever lives there",
                "Ride in to the beach and drag the raft up", "oar",
                L("Come through the gap in the reef", "Cross the reef at high tide, or riding light", "Get your things back off the crabs' pile", "Lead the boar out of the hut with food, or with the captain's portrait"),
                L("No white water in the gap", "The wet line on the rocks", "Tracks from your raft to the pile", "He eats fruit that falls by the door, and charges any face he sees")),
            E(FindKind.LargeIsland, "Hills, for minutes before you get there", "Everything, and high ground for a beacon", "It takes a night, and the tide wants your raft",
                "Land, and walk up the path you can see", "hammer", L("Round by the cove for ship's timber", "Up by the spring and the saddle behind", "Open the rockfall in the sea cave"),
                L("The ribs of a ship on the beach", "The green gets thicker towards water", "Air moving through the stones")),
            E(FindKind.Whale, "A blow of breath, always in the same place", "She is wound in a whaler's line with his casks still on it", "Sharks are waiting for her to tire, and she rolls when she is hurt",
                "Take the casks, or cut her loose", "rope", L("Cut only while she breathes out", "Tie on before the last cut and be towed"),
                L("Her skin twitches while she holds her breath", "She drags the casks after her every time she pulls")),
            E(FindKind.OtherRaft, "A lantern where no lantern should be", "It is laid out like yours was, and has something you left behind", "Only there in the dark, and you must step off your own raft",
                "Step across when the rafts touch", "rope", L("Tie the two together first"), L("The rafts knock together every six seconds or so")),
            E(FindKind.FogBank, "A white wall, and a bell inside it", "The way deeper into the story", "You go round in circles",
                "Go in, or go round", "bell", L("Ring your own bell and follow the answer"), L("Your bell hums when the other one sounds")),
        };
        public static FindEntry Get(FindKind k) { foreach (var e in All) if (e.Kind == k) return e; return null; }
    }
}
