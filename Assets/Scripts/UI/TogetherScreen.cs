using System;
using System.Collections.Generic;
using Ahoy.Net;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ahoy.UI
{
    /// <summary>
    /// Playing together, from the main menu: host or join, the code, waiting for each other, and what went wrong if it did. One
    /// panel that looks and handles like the settings, with a way back from every page. Shows what the session is really doing
    /// rather than keeping its own idea of it, so it also appears by itself when a line is opened some other way.
    /// </summary>
    public sealed class TogetherScreen
    {
        enum Page { Name, Choose, Code, Busy, Host, Guest, Trouble }

        sealed class Row { public string Label; public Action Press; public RectTransform Rect; public Text Text; public float Y; public bool On; }

        /// What a code can be made of, and how long. The relay never uses vowels or anything that looks like something else.
        public const string Letters = "6789BCDFGHJKLMNPQRTW";
        const int Shortest = 6, Longest = 12, Columns = 10;
        /// The letters for a name, for a controller. Two wide keys go under them: space and delete. A keyboard can type more than these.
        const string NameLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ-'._1234567890";
        const float Tile = 62f, TileStep = 68f, CodeSize = 92f, CodeHeight = 132f, LineHeight = 40f, LineText = 27f;

        readonly RectTransform _root, _panel, _select, _here, _grid; readonly CanvasGroup _group; readonly Text _title, _lines, _code; readonly GlyphView _delete; readonly Text _deleteWords;
        readonly Text _name; readonly RectTransform _nameGrid, _nameHere; readonly RectTransform[] _keys = new RectTransform[NameLetters.Length + 2]; readonly Text[] _keyText = new Text[NameLetters.Length + 2];
        readonly List<Row> _rows = new List<Row>(); readonly RectTransform[] _tiles = new RectTransform[20]; readonly Text[] _tileText = new Text[20];
        Page _page; bool _open, _hadFriend, _friendLeft, _typing, _clicked, _wasOnline, _padShown; string _typed = "", _said = "", _shownCode = ""; string _mine = ""; bool _capitals = true, _first; float _alpha, _repeat, _time, _copied, _sure, _erase; int _focus, _tile = -1, _repeats; Vector2Int _dir; Vector2 _mouse;
        Spring _selY, _pop = new Spring(0f), _selPop = new Spring(1f);

        public bool IsOpen => _open;
        /// Is there any reason to have a row for it in the main menu?
        public static bool Offered => Together.Offered;
        /// Someone opened a line without coming through the menu: the command line, or the editor.
        public static bool Called => (Together.Session != null || Together.Unsaid != Fault.None) && Run.State == RunState.Title;

        public TogetherScreen(UiRoot ui, Transform above)
        {
            var mid = new Vector2(0.5f, 0.5f); var top = new Vector2(0.5f, 1f);
            _root = Kit.Fill("Play together", ui.Canvas); _root.SetSiblingIndex(above.GetSiblingIndex() + 1); _group = Kit.Group(_root, 0f);
            var dim = Kit.Fill("dim", _root).gameObject.AddComponent<Image>(); dim.color = Kit.A(Kit.Hex("0a1620"), 0.62f); dim.raycastTarget = false;
            _panel = Kit.Box("Panel", _root, mid, mid, Vector2.zero, new Vector2(Layout.PanelWidth, 600f));
            var back = Kit.Pic("panel", _panel, Vector2.zero, Vector2.zero); back.rectTransform.anchorMin = Vector2.zero; back.rectTransform.anchorMax = Vector2.one;
            _title = Kit.Words("", _panel, Kit.Display, Layout.PanelTitle, Kit.Cream, TextAnchor.MiddleCenter, top, mid, new Vector2(0f, -Layout.PanelTitleY));
            _code = Kit.Words("", _panel, Kit.Display, CodeSize, Kit.Amber, TextAnchor.MiddleCenter, top, mid, Vector2.zero);
            _lines = Kit.Words("", _panel, Kit.Body, LineText, Kit.Cream, TextAnchor.UpperCenter, top, top, Vector2.zero, false); _lines.lineSpacing = 1.1f;

            _grid = Kit.Box("Letters", _panel, top, top, Vector2.zero, new Vector2(Columns * TileStep, 2f * TileStep));
            _here = Kit.Pic("select", _grid, Vector2.zero, new Vector2(Tile, Tile)).rectTransform; Kit.Round(_here.GetComponent<Image>(), Tile);
            for (int i = 0; i < _tiles.Length; i++)
            {
                _tiles[i] = Kit.Box("Letter", _grid, mid, mid, new Vector2((i % Columns - (Columns - 1) * 0.5f) * TileStep, (0.5f - i / Columns) * TileStep), new Vector2(TileStep, TileStep));
                _tileText[i] = Kit.Words(Letters[i].ToString(), _tiles[i], Kit.Display, 36f, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, Vector2.zero, false);
            }
            // Names go in the body font, here and everywhere: the other one has no letters for half of Europe.
            _name = Kit.Words("", _panel, Kit.Body, Layout.NameSize, Kit.Amber, TextAnchor.MiddleCenter, top, mid, Vector2.zero);
            _name.supportRichText = _lines.supportRichText = false;
            _nameGrid = Kit.Box("Name letters", _panel, top, top, Vector2.zero, new Vector2(Columns * Layout.NameKeyStep, 5f * Layout.NameKeyStep));
            _nameHere = Kit.Pic("select", _nameGrid, Vector2.zero, new Vector2(Layout.NameKey, Layout.NameKey)).rectTransform; Kit.Round(_nameHere.GetComponent<Image>(), Layout.NameKey);
            for (int i = 0; i < _keys.Length; i++)
            {
                bool wide = i >= NameLetters.Length; float k = Layout.NameKeyStep, x = wide ? (i == NameLetters.Length ? -2.5f : 2.5f) * k : (i % Columns - (Columns - 1) * 0.5f) * k;
                _keys[i] = Kit.Box("Key", _nameGrid, mid, mid, new Vector2(x, (2f - i / Columns) * k), new Vector2(wide ? k * 5f : k, k));
                _keyText[i] = Kit.Words(!wide ? NameLetters[i].ToString() : i == NameLetters.Length ? "Space" : "Delete", _keys[i], Kit.Body, wide ? 28f : 34f, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, Vector2.zero, false);
            }
            _delete = new GlyphView(_panel, 34f); _delete.Rect.anchorMin = _delete.Rect.anchorMax = top; _delete.Rect.pivot = mid;
            _deleteWords = Kit.Words("Delete", _panel, Kit.Body, 22f, Kit.Faded, TextAnchor.MiddleLeft, top, new Vector2(0f, 0.5f), Vector2.zero, false);

            _select = Kit.Pic("select", _panel, top, mid, Vector2.zero, new Vector2(Layout.PanelWidth - Layout.RowInset * 2f, Layout.RowHeight + 4f)).rectTransform;
            Kit.Round(_select.GetComponent<Image>(), Layout.RowHeight + 4f);
            for (int i = 0; i < 4; i++)
            {
                var r = new Row { Rect = Kit.Box("Row", _panel, top, mid, Vector2.zero, new Vector2(Layout.PanelWidth - Layout.RowInset * 2f, Layout.RowHeight)) };
                r.Text = Kit.Words("", r.Rect, Kit.Display, Layout.RowText * 1.18f, Kit.Cream, TextAnchor.MiddleCenter, mid, mid, Vector2.zero, false);
                _rows.Add(r);
            }
        }

        // ------------------------------------------------------------------ open and close

        public void Open()
        {
            if (_open) return;
            _open = true; _typed = ""; _wasOnline = Together.Session != null; _hadFriend = _friendLeft = false; _dir = Vector2Int.zero;
            Sfx.PlayUi("ui_select", 0.7f);
            _first = Together.Session == null && Together.Unsaid == Fault.None && !GameSettings.PlayerNameAsked;
            Go(_first ? Page.Name : Page.Choose); _pop.Snap(0f);
            if (Mouse.current != null) _mouse = Mouse.current.position.ReadValue();
        }

        void Close() { _open = false; Listen(false); Sfx.PlayUi("ui_select", 0.6f); }

        /// Typed letters come from the keyboard itself, so that any layout works.
        void Listen(bool on)
        {
            if (on == _typing) return;
            _typing = on;
            if (Keyboard.current == null) { _typing = false; return; }
            if (on) Keyboard.current.onTextInput += Type; else Keyboard.current.onTextInput -= Type;
        }

        void Type(char c)
        {
            // Left over from a game that was stopped in the middle of typing.
            if (_root == null) { if (Keyboard.current != null) Keyboard.current.onTextInput -= Type; return; }
            if (_page == Page.Name) { if (!char.IsControl(c)) Letter(c); return; }
            c = char.ToUpperInvariant(c);
            if (Letters.IndexOf(c) >= 0) Put(c); else if (c > ' ' && c < (char)127) Sfx.PlayUi("ui_move", 0.3f);
        }

        void Put(char c)
        {
            if (_page != Page.Code || _typed.Length >= Longest) return;
            _typed += c; Sfx.PlayUi("ui_move", 0.7f); Written();
        }

        void Delete() { if (_typed.Length == 0) return; _typed = _typed.Substring(0, _typed.Length - 1); Sfx.PlayUi("ui_move", 0.5f); Written(); }

        /// One more letter of the name, if it is one that names can have and there is room.
        void Letter(char c)
        {
            string more = _mine + c;
            bool fits = more.Length <= Names.Longest && (c == ' ' ? _mine.Length > 0 && _mine[_mine.Length - 1] != ' ' : Names.Clean(more) == more);
            if (fits) { _mine = more; Named(); }
            Sfx.PlayUi("ui_move", fits ? 0.7f : 0.3f);
        }

        void Erase() { if (_mine.Length == 0) return; _mine = _mine.Substring(0, _mine.Length - 1); Sfx.PlayUi("ui_move", 0.5f); Named(); }

        /// Shows the name so far, small enough to fit, and turns the letters to capitals where a word begins.
        void Named()
        {
            _name.text = _mine + "|"; _name.fontSize = Mathf.RoundToInt(Layout.NameSize);
            float w = _name.preferredWidth; if (w > Layout.NameWidest) _name.fontSize = Mathf.FloorToInt(Layout.NameSize * Layout.NameWidest / w);
            char last = _mine.Length > 0 ? _mine[_mine.Length - 1] : ' '; bool capitals = last == ' ' || last == '-' || last == '.';
            if (capitals == _capitals) return;
            _capitals = capitals;
            for (int i = 0; i < 26; i++) _keyText[i].text = Key(i).ToString();
        }

        char Key(int i) => _capitals ? NameLetters[i] : char.ToLowerInvariant(NameLetters[i]);

        void Settle()
        {
            GameSettings.PlayerName = _mine; GameSettings.Save(); Together.MyName = GameSettings.PlayerName;
            _first = false; Sfx.PlayUi("ui_select", 0.7f); Go(Page.Choose);
        }

        void Paste()
        {
            if (_page == Page.Name)
            {
                string got = Names.Clean(GUIUtility.systemCopyBuffer);
                if (got.Length > 0) { _mine = got; Sfx.PlayUi("ui_select", 0.7f); Named(); }
                return;
            }
            string s = GUIUtility.systemCopyBuffer ?? ""; var kept = "";
            for (int i = 0; i < s.Length && i < 200 && kept.Length < Longest; i++) { char c = char.ToUpperInvariant(s[i]); if (Letters.IndexOf(c) >= 0) kept += c; else if (!char.IsWhiteSpace(c) && c != '-') { kept = ""; break; } }
            if (kept.Length == 0) { Say("There's no code on the clipboard."); return; }
            _typed = kept; Sfx.PlayUi("ui_select", 0.7f); Written();
        }

        void Written()
        {
            Say(Help()); var s = "";
            for (int i = 0; i < Mathf.Max(Shortest, _typed.Length); i++) s += (i > 0 ? " " : "") + (i < _typed.Length ? _typed[i] : '_');
            _code.text = s; _code.fontSize = Mathf.RoundToInt(_typed.Length > 8 ? CodeSize * 0.62f : CodeSize);
        }

        // ------------------------------------------------------------------ what each page has

        void Go(Page p)
        {
            _page = p; _focus = 0; _tile = Writing && Controls.UsingGamepad ? 0 : -1; _erase = 0f; _copied = 0f; _sure = 0f;
            foreach (var r in _rows) r.On = false;
            switch (p)
            {
                case Page.Name: Set(0, "Done", Settle); Set(1, "Back", Back); break;
                case Page.Choose:
                    Set(0, "Host", Host); Set(1, "Join", () => Go(Page.Code)); Set(3, "Back", Close);
                    Set(2, GameSettings.PlayerName.Length > 0 ? "Name: " + GameSettings.PlayerName : "Your name", () => Go(Page.Name)); break;
                case Page.Code: Set(0, "Join", Join); Set(1, "Paste", Paste); Set(2, "Back", Back); _focus = 0; break;
                case Page.Busy: Set(0, "Back", Back); break;
                case Page.Host: Set(1, "Copy the code", Copy); Set(2, "Stop hosting", Back); if (_hadFriend) Set(0, "Start", Begin); else _focus = 1; break;
                case Page.Guest: Set(0, "Leave", Back); break;
                case Page.Trouble: Set(0, "Try again", () => { if (_typed.Length > 0) Go(Page.Code); else Go(Page.Choose); }); Set(1, "Back", Close); break;
            }
            // The row with the name on, like every name, is in the body font.
            _rows[2].Text.font = p == Page.Choose && GameSettings.PlayerName.Length > 0 ? Kit.Body : Kit.Display; _rows[2].Text.supportRichText = false;
            Listen(Writing);
            _title.text = p == Page.Name ? "Your name" : p == Page.Code ? "Type the code" : p == Page.Trouble ? "That didn't work" : "Online";
            if (p == Page.Name) { _mine = GameSettings.PlayerName; Named(); }
            if (p == Page.Code) Written(); else { _shownCode = null; Tell(); }
            LayOut(); _selY.Snap(_rows[_focus].Y); _selPop.Velocity += 1.6f; _pop.Snap(0.86f);
        }

        /// A page where the keyboard writes instead of choosing.
        bool Writing => _page == Page.Code || _page == Page.Name;

        void Set(int i, string label, Action press) { var r = _rows[i]; r.On = true; r.Label = label; r.Press = press; r.Text.text = label; }

        string Help() => Controls.UsingGamepad ? "Your friend can see it on their screen." : "Your friend can see it on their screen. Type it, or press Ctrl+V.";

        void Say(string s) { if (s == _said) return; _said = s; _lines.text = s; LayOut(); }

        /// The words for whatever is going on right now.
        void Tell()
        {
            var s = Together.Session;
            switch (_page)
            {
                case Page.Name: Say("Your friend will see it over your head.\nYou can leave it empty."); break;
                case Page.Choose: Say("One of you hosts and gets a code.\nThe other joins with it."); break;
                case Page.Busy: Say(s != null && s.IsHost ? "Getting you a code..." : "Looking for your friend's ship..."); break;
                case Page.Host:
                    Say(s == null ? "" : s.FriendHere ? s.Stalled ? "Can't hear " + Mate.Then + " just now..." : _sure > 0f ? "You're connected, but this version can't play together yet." : Mate.First + " is here!"
                        : _friendLeft ? Mate.First + " has gone. The same code still works." : "Give your friend this code.\nWaiting for them to join...");
                    break;
                case Page.Guest: Say(s != null && s.Stalled ? "Can't hear " + Mate.Then + " just now..." : "You're in!\nWaiting for " + Mate.Then + " to start..."); break;
                case Page.Trouble: Say(Plain(Together.Last)); break;
            }
            string code = _page == Page.Host && s != null ? s.Code : "";
            if (code == _shownCode || _page == Page.Code) return;
            _shownCode = code; _code.text = code.Length > 0 && code.IndexOf('.') < 0 ? string.Join(" ", code.ToCharArray()) : code;
            _code.fontSize = Mathf.RoundToInt(code.Length > 8 ? CodeSize * 0.62f : CodeSize); LayOut();
        }

        /// One plain sentence for each thing that can go wrong, and what to do about it.
        public static string Plain(Fault f)
        {
            switch (f)
            {
                case Fault.WrongCode: return "No ship has that code.\nCheck it with your friend, or ask them to host again.";
                case Fault.NoInternet: return "Can't get online.\nCheck your internet connection and try again.";
                case Fault.Full: return "That ship already has two captains.";
                case Fault.Version: return "You have different versions of the game.\nYou both need the same one.";
                case Fault.Trying: return "One of you is trying out something the other isn't.\nStart both games the same way.";
                case Fault.NotSetUp: return "Online play isn't set up for this copy of the game.";
                case Fault.ServiceTrouble: return "The online service isn't answering properly.\nTry again in a few minutes.";
                case Fault.HostLeft: return Mate.First + " has stopped hosting.";
                case Fault.GuestLeft: return Mate.First + " has left.";
                case Fault.LostTouch: return "Lost touch with " + Mate.Then + ".";
                case Fault.NoAnswer: return "Nobody answered.\nCheck that your friend is still hosting.";
                case Fault.PortInUse: return "Something else on this PC is using that connection.\nIs the game already hosting?";
                case Fault.BadData: return "The connection went wrong.\nTry again.";
                default: return "Something went wrong.\nTry again.";
            }
        }

        // ------------------------------------------------------------------ what the rows do

        void Host() { _typed = ""; _hadFriend = _friendLeft = false; Opened(Together.Host(Together.Online)); }
        void Join()
        {
            if (_typed.Length < Shortest) { Say(_typed.Length == 0 ? "Type your friend's code first." : "That's too short. Codes have at least six letters."); return; }
            Opened(Together.Join(Together.Online, _typed));
        }
        void Opened(Session s) { Sfx.PlayUi("ui_select", 0.7f); _wasOnline = s != null; Go(s != null ? Page.Busy : Page.Trouble); }
        void Copy() { var s = Together.Session; if (s == null || s.Code.Length == 0) return; GUIUtility.systemCopyBuffer = s.Code; _copied = 2f; _rows[1].Text.text = "Copied"; Sfx.PlayUi("ui_select", 0.7f); }
        void Begin()
        {
            var s = Together.Session; if (s == null || !s.FriendHere) return;
            if (Together.Begin == null) { _sure = 4f; Tell(); return; }
            Sfx.PlayUi("ui_start", 1f); Together.Begin();
        }

        void Back()
        {
            // Away from the name without changing it.
            if (_page == Page.Name && !_first) { Sfx.PlayUi("ui_select", 0.6f); Go(Page.Choose); return; }
            if (_page == Page.Name || _page == Page.Choose || _page == Page.Trouble) { Close(); return; }
            var to = _page == Page.Busy && _typed.Length > 0 ? Page.Code : Page.Choose;
            _wasOnline = false; Together.Leave();
            Sfx.PlayUi("ui_select", 0.6f); Go(to);
        }

        // ------------------------------------------------------------------ every frame

        /// True if this screen has the buttons this frame.
        public bool Tick(float dt, bool listen)
        {
            bool title = Run.State == RunState.Title, took = _open;
            if (_open && !title) { _open = false; Listen(false); }
            if (title && !_open && Called)
            {
                Open(); took = true;
                // Lost the host in the middle of a run: say so, once.
                if (Together.Session == null) { _wasOnline = false; Go(Page.Trouble); }
                Together.Unsaid = Fault.None;
            }
            if (_open) Follow();
            if (_open && took && listen)
            {
                _time += dt;
                // The press that opened it isn't also the first choice in it.
                if (_time > 0.05f) Drive(dt);
            }
            else if (!_open) _time = 0f;

            _alpha = Mathf.MoveTowards(_alpha, _open ? 1f : 0f, dt * 6.5f);
            _group.Show(Ease.InOut(_alpha));
            if (_alpha > 0f) Paint(dt);
            return took;
        }

        /// Turns to the page that fits what the session is doing.
        void Follow()
        {
            var s = Together.Session;
            if (s == null)
            {
                if (_wasOnline) { _wasOnline = false; Go(Together.Last == Fault.Cancelled ? Page.Choose : Page.Trouble); }
                return;
            }
            _wasOnline = true;
            bool here = s.FriendHere;
            if (_hadFriend && !here) _friendLeft = true; else if (here) _friendLeft = false;
            bool changed = here != _hadFriend; _hadFriend = here;
            var want = s.Phase == SessionPhase.Opening || !s.IsHost && !here ? Page.Busy : s.IsHost ? Page.Host : Page.Guest;
            if (want != _page || changed && want == Page.Host) { if (here && changed) Sfx.PlayUi("ui_start", 0.6f); Go(want); }
            else Tell();
        }

        void Drive(float dt)
        {
            var kb = Keyboard.current; var pad = Gamepad.current; bool writing = Writing;
            if (_sure > 0f) _sure -= dt;
            if (_copied > 0f && (_copied -= dt) <= 0f && _page == Page.Host) _rows[1].Text.text = _rows[1].Label;

            // While typing, letters are letters: only the arrows, the stick and the d-pad move about, and backspace deletes.
            bool back = Controls.PauseDown || (writing ? kb != null && kb.escapeKey.wasPressedThisFrame || pad != null && pad.buttonEast.wasPressedThisFrame : Controls.BackDown);
            if (back) { Back(); return; }
            var move = writing ? Vector2.zero : Controls.MenuMove;
            if (writing)
            {
                if (kb != null)
                {
                    move = new Vector2((kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed ? 1f : 0f), (kb.upArrowKey.isPressed ? 1f : 0f) - (kb.downArrowKey.isPressed ? 1f : 0f));
                    // Held down, it goes on deleting.
                    if (kb.backspaceKey.wasPressedThisFrame) { Rub(); _erase = 0.4f; } else if (kb.backspaceKey.isPressed && (_erase -= dt) <= 0f) { Rub(); _erase = 0.06f; }
                    if ((kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed) && kb.vKey.wasPressedThisFrame || kb.leftShiftKey.isPressed && kb.insertKey.wasPressedThisFrame) Paste();
                    if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { if (_tile >= 0) Pick(_tile); else Press(_focus); return; }
                }
                if (pad != null && pad.leftStick.ReadValue().sqrMagnitude > move.sqrMagnitude) move = pad.leftStick.ReadValue();
                if (pad != null && pad.buttonWest.wasPressedThisFrame) Rub();
            }
            if (pad != null) { var d = pad.dpad.ReadValue(); if (d.sqrMagnitude > move.sqrMagnitude) move = d; }

            var dir = Vector2Int.zero;
            if (Mathf.Abs(move.y) > 0.5f && Mathf.Abs(move.y) >= Mathf.Abs(move.x)) dir.y = move.y > 0f ? 1 : -1;
            else if (Mathf.Abs(move.x) > 0.5f) dir.x = move.x > 0f ? 1 : -1;
            bool fire = false;
            if (dir != _dir) { _dir = dir; _repeat = 0.38f; _repeats = 0; fire = dir != Vector2Int.zero; }
            else if (dir != Vector2Int.zero && (_repeat -= dt) <= 0f) { _repeats++; _repeat = 0.1f; fire = true; }
            if (fire) Step(dir);

            _clicked = false; MouseDrive();
            if (_clicked) return;
            bool yes = writing ? pad != null && pad.buttonSouth.wasPressedThisFrame : Controls.ConfirmDown;
            if (!yes) return;
            if (_tile >= 0) Pick(_tile); else Press(_focus);
        }

        void Press(int i) { if (!_rows[i].On) return; _selPop.Velocity -= 5f; _rows[i].Press(); }
        void Rub() { if (_page == Page.Name) Erase(); else Delete(); }
        void Pick(int i)
        {
            _selPop.Velocity -= 5f;
            if (_page == Page.Code) Put(Letters[i]);
            else if (i > NameLetters.Length) Erase(); else Letter(i == NameLetters.Length ? ' ' : Key(i));
        }

        /// Among the letters of a name. The bottom two keys are each five letters wide. False when it goes off the top or bottom.
        bool StepKey(Vector2Int dir)
        {
            int wide = NameLetters.Length, rows = wide / Columns;
            if (_tile >= wide)
            {
                if (dir.x != 0) Hover(_tile == wide ? wide + 1 : wide); else if (dir.y > 0) Hover((rows - 1) * Columns + (_tile == wide ? 2 : 7)); else return false;
                return true;
            }
            int x = _tile % Columns, y = _tile / Columns;
            if (dir.x != 0) { Hover((x + dir.x + Columns) % Columns + y * Columns); return true; }
            y -= dir.y; if (y < 0) return false;
            Hover(y < rows ? x + y * Columns : x < Columns / 2 ? wide : wide + 1); return true;
        }

        /// Up and down through the letters and then the rows, round and round. Sideways only among the letters.
        void Step(Vector2Int dir)
        {
            if (_tile >= 0 && _page == Page.Name)
            {
                if (!StepKey(dir)) FocusRow(dir.y > 0 ? LastRow() : FirstRow());
                return;
            }
            if (_tile >= 0)
            {
                int x = _tile % Columns, y = _tile / Columns;
                if (dir.x != 0) { Hover((x + dir.x + Columns) % Columns + y * Columns); return; }
                if (y - dir.y == 0 || y - dir.y == 1) { Hover(x + (y - dir.y) * Columns); return; }
                _tile = -1; _focus = -1; FocusRow(dir.y > 0 ? LastRow() : FirstRow()); return;
            }
            if (dir.y == 0) return;
            int i = _focus - dir.y;
            while (i >= 0 && i < _rows.Count && !_rows[i].On) i -= dir.y;
            if (i >= 0 && i < _rows.Count) { FocusRow(i); return; }
            if (_page == Page.Name && _nameGrid.gameObject.activeSelf) Hover(dir.y > 0 ? NameLetters.Length : 0);
            else if (_page == Page.Code) Hover(dir.y > 0 ? Columns + Columns / 2 : Columns / 2); else FocusRow(dir.y > 0 ? LastRow() : FirstRow());
        }

        int FirstRow() { for (int i = 0; i < _rows.Count; i++) if (_rows[i].On) return i; return 0; }
        int LastRow() { for (int i = _rows.Count - 1; i > 0; i--) if (_rows[i].On) return i; return 0; }
        void FocusRow(int i) { if (i == _focus && _tile < 0) return; if (_tile >= 0 || _focus < 0) _selY.Snap(_rows[i].Y); _tile = -1; _focus = i; _selPop.Velocity += 1.6f; Sfx.PlayUi("ui_move", 0.7f); }
        void Hover(int i) { if (i == _tile) return; _tile = i; _selPop.Velocity += 1.6f; Sfx.PlayUi("ui_move", 0.7f); }

        void MouseDrive()
        {
            var m = Mouse.current;
            if (m == null || !Cursor.visible) return;
            var p = m.position.ReadValue(); bool moved = (p - _mouse).sqrMagnitude > 1f, down = m.leftButton.wasPressedThisFrame; _mouse = p;
            if (!moved && !down) return;
            if (_page == Page.Code)
                for (int i = 0; i < _tiles.Length; i++)
                    if (RectTransformUtility.RectangleContainsScreenPoint(_tiles[i], p, null)) { Hover(i); if (down) { _clicked = true; Pick(i); } return; }
            if (_page == Page.Name && _nameGrid.gameObject.activeSelf)
                for (int i = 0; i < _keys.Length; i++)
                    if (RectTransformUtility.RectangleContainsScreenPoint(_keys[i], p, null)) { Hover(i); if (down) { _clicked = true; Pick(i); } return; }
            // Off the letters again, so that Enter means Join and not whichever letter the mouse last crossed.
            if (_tile >= 0) { _tile = -1; _focus = FirstRow(); _selY.Snap(_rows[_focus].Y); }
            for (int i = 0; i < _rows.Count; i++)
                if (_rows[i].On && RectTransformUtility.RectangleContainsScreenPoint(_rows[i].Rect, p, null)) { FocusRow(i); if (down) { _clicked = true; Press(i); } return; }
        }

        // ------------------------------------------------------------------ drawing

        void LayOut()
        {
            float y = -Layout.RowsTop; bool writing = _page == Page.Code, name = _page == Page.Name, code = writing || _page == Page.Host;
            _code.gameObject.SetActive(code);
            if (code) { _code.rectTransform.anchoredPosition = new Vector2(0f, y - CodeHeight * 0.42f); y -= CodeHeight; }
            _name.gameObject.SetActive(name);
            if (name) { _name.rectTransform.anchoredPosition = new Vector2(0f, y - 46f); y -= 104f; }
            _lines.rectTransform.anchoredPosition = new Vector2(0f, y);
            int lines = 1; foreach (char c in _said) if (c == '\n') lines++;
            y -= lines * LineHeight + 24f;
            _grid.gameObject.SetActive(writing);
            if (writing) { _grid.anchoredPosition = new Vector2(0f, y); y -= 2f * TileStep + 14f; }
            _padShown = Controls.UsingGamepad; bool delete = writing && _padShown;
            // With a keyboard there is nothing to pick from: they type.
            _nameGrid.gameObject.SetActive(name && _padShown);
            if (name && _padShown) { _nameGrid.anchoredPosition = new Vector2(0f, y); y -= 5f * Layout.NameKeyStep + 14f; }
            _delete.Rect.gameObject.SetActive(delete); _deleteWords.gameObject.SetActive(delete);
            if (delete) { _delete.Set(Act.Grab); _delete.Rect.anchoredPosition = new Vector2(-48f, y - 18f); _deleteWords.rectTransform.anchoredPosition = new Vector2(-22f, y - 18f); y -= 50f; }
            foreach (var r in _rows)
            {
                if (r.Rect.gameObject.activeSelf != r.On) r.Rect.gameObject.SetActive(r.On);
                if (!r.On) continue;
                r.Y = y - Layout.RowHeight * 0.5f; r.Rect.anchoredPosition = new Vector2(0f, r.Y); y -= Layout.RowHeight;
            }
            _panel.sizeDelta = new Vector2(Layout.PanelWidth, -y + Layout.PanelBottom);
            if (_focus >= 0) _selY.Snap(_rows[_focus].Y);
        }

        void Paint(float dt)
        {
            if (_open && _page == Page.Name && _padShown != Controls.UsingGamepad) { _tile = Controls.UsingGamepad ? 0 : -1; _focus = FirstRow(); LayOut(); }
            if (_open && _page == Page.Code && _padShown != Controls.UsingGamepad) { if (Controls.UsingGamepad && _tile < 0 && _typed.Length == 0) _tile = 0; Written(); LayOut(); }
            float open = _pop.Step(1f, 2.6f, 0.62f, dt), pop = _selPop.Step(1f, 3f, 0.45f, dt);
            _panel.localScale = Vector3.one * (_open ? Mathf.LerpUnclamped(0.9f, 1f, open) : Mathf.Lerp(0.95f, 1f, _alpha));
            bool letters = _tile >= 0; float y = _selY.Step(_rows[Mathf.Max(0, _focus)].Y, 5.5f, 0.8f, dt); var squash = new Vector3(pop, 1f - (pop - 1f) * 0.5f, 1f);
            if (_select.gameObject.activeSelf == letters) _select.gameObject.SetActive(!letters);
            if (_here.gameObject.activeSelf != letters) _here.gameObject.SetActive(letters);
            _select.anchoredPosition = new Vector2(0f, y); _select.localScale = squash;
            foreach (var r in _rows) if (r.On) r.Text.Tint(letters ? Kit.Cream : Color.Lerp(Kit.Cream, Kit.Ink, Mathf.Clamp01(1f - Mathf.Abs(y - r.Y) / (Layout.RowHeight * 0.6f))));
            if (_page == Page.Name)
            {
                if (_nameHere.gameObject.activeSelf != letters) _nameHere.gameObject.SetActive(letters);
                if (letters) { bool wide = _tile >= NameLetters.Length; _nameHere.anchoredPosition = _keys[_tile].anchoredPosition; _nameHere.sizeDelta = new Vector2(_keys[_tile].sizeDelta.x - Layout.NameKeyStep + Layout.NameKey, Layout.NameKey); _nameHere.localScale = wide ? Vector3.one : squash; }
                for (int i = 0; i < _keyText.Length; i++) _keyText[i].Tint(i == _tile ? Kit.Ink : Kit.Cream);
            }
            if (_page != Page.Code) return;
            if (letters) { _here.anchoredPosition = _tiles[_tile].anchoredPosition; _here.localScale = squash; }
            for (int i = 0; i < _tileText.Length; i++) _tileText[i].Tint(i == _tile ? Kit.Ink : Kit.Cream);
        }
    }
}
