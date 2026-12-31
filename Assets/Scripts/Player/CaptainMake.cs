using UnityEngine;
using Ahoy.AtSea;

namespace Ahoy
{
    /// Holding one thing against another. What fits with what: Sea/Making/Crafts.cs.
    public sealed partial class Captain
    {
        const float LooksEvery = 0.12f, UndoSeconds = 0.8f;
        MakePose _makePose; int _fits = -1, _undoes = -1, _works = -1; float _looksIn, _made, _makeRest; Vector3 _fitAt; bool _makeSpent;

        /// At work with both hands.
        bool Making => _works >= 0;
        /// 0 when not. How far it is.
        internal float MakeProgress => Making || _aid == Aid.Hands ? HoldProgress : 0f;
        /// Something in the hands would go with something else: they turn towards it a little by themselves.
        bool Eager => _fits >= 0 && !Making && !Eating && !Striking && _makeRest <= 0f;

        /// What a hold of Use would make or undo here. Looked for now and then: it goes through everything that lies about.
        void LookAbout(bool here, float dt)
        {
            _makeRest -= dt; if (!Controls.UseHeld) _makeSpent = false; var m = LegSea.Current?.Making; if (!here || m == null || _makeRest > 0f) { _fits = _undoes = -1; _looksIn = 0f; return; }
            if ((_looksIn -= dt) > 0f) return; _looksIn = LooksEvery;
            _fits = _hands.HandsBusy ? m.Fits(this, Net.Duo.Me, out _fitAt) : -1; _undoes = _hands.HandsBusy ? -1 : m.Undoes(this, out _fitAt);
            if (!_hands.HandsBusy && _undoes < 0) _fits = m.Fits(this, Net.Duo.Me, out _fitAt); // with bare hands there is only the water to be got out
        }

        /// holds: Use has been down for longer than a tap. True while they are at it; they stand still for it.
        bool TickMake(bool here, bool holds, float dt, ref Vector3 wish)
        {
            int job = !here || !holds || _makeSpent ? -1 : _fits >= 0 ? _fits : _undoes >= 0 ? 100 + _undoes : -1; if (Controls.JumpDown || Controls.ThrowDown || Controls.DropDown) job = -1;
            if (job < 0) { if (Making) { _works = -1; HoldProgress = 0f; } return false; }
            var m = LegSea.Current.Making; float was = _made; if (_works != job) { _works = job; _made = was = 0f; EndEmote(); }
            float all = job >= 100 ? UndoSeconds : m.Seconds(job, this); _made += dt; HoldProgress = Mathf.Clamp01(_made / all); wish = Vector3.zero;
            if (was <= 0f || Mathf.Floor(was / 0.62f) != Mathf.Floor(_made / 0.62f)) { Sfx.PlayAt("craft_work", _fitAt, 0.6f); Controls.Rumble(0.10f, 0.16f, 0.07f); }
            if (_made < all) return true;
            // Whoever leads looks again and gives what comes of it.
            LegSea.Current.Ask(job >= 100 ? LegDeed.TakeDown : LegDeed.Make, job >= 100 ? job - 100 : job); Sfx.PlayAt("craft_done", _fitAt, 0.8f); Controls.Rumble(0.35f, 0.5f, 0.14f);
            bool again = job < 100 && Crafts.All[job].Again; _works = -1; HoldProgress = 0f; if (again) Build.Over(LegSea.Current, this, Crafts.All[job].Bare ? 0.35f : 1f); if (again) { _made = 0f; return true; }
            _fits = _undoes = -1; _makeSpent = true; _makeRest = Net.Duo.On ? 0.6f : 0.2f; // until the word has gone there and back
            return false;
        }

        // ---- the book

        /// The captain has the notebook open. They can walk with it, and anything else they do puts it away.
        internal bool Reads { get; private set; } int _bookTurns;
        /// Goes up when a page is turned. The UI says when there is no page left to turn: CloseBook.
        internal int BookTurns => _bookTurns;
        internal void CloseBook() { if (!Reads) return; Reads = false; Sfx.PlayUi("page", 0.6f); }

        void TickBook(bool may)
        {
            bool can = may && Using.Here && LegSea.Current?.Making != null && !_motor.Swimming && !_motor.Lifted && !Paddling && !Making && !Striking && !Eating && !Run.MenuOpen;
            if (Reads && (!can || Controls.UseDown || Controls.GrabDown || Controls.ThrowDown || Controls.DropDown || Controls.AimHeld || Controls.JumpDown || Controls.EmoteHeld || Controls.CargoHeld || Controls.PeeDown || Controls.BackDown)) { CloseBook(); return; }
            if (!Controls.BookDown || !can) return;
            if (Reads) { _bookTurns++; return; }
            _reads = false; Reads = true; _bookTurns = 0; EndEmote(); Sfx.PlayUi("page", 0.9f);
        }

        /// Beside the button: only what they have made before is called by its name.
        string MakeWords => _undoes >= 0 ? "Hold to take down" : _fits >= 0 ? CraftBook.Knows(Crafts.All[_fits].Id) ? "Hold: " + Crafts.All[_fits].Name.ToLowerInvariant() : "Hold" : "";

        /// Tar and flames: does this thing need something burning to be lit by?
        bool CanLight(ItemObject thing) => thing.Def.Id != "torch" || LegSea.Current?.Making != null && LegSea.Current.Making.Flame(this);
    }
}
