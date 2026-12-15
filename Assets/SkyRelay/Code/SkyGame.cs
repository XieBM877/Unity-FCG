using UnityEngine;

namespace FCG.SkyRelay
{
    public enum Page { Title, Help, Map, Brief, Play, Pause, Result, Ending, Bonus, Mailbox }
    public enum Command { None, Begin, Map, Help, Home, Brief, Depart, Restart, Resume, Next, End, Bonus, Back, Read, Older, Newer }

    public sealed class SkyGame : MonoBehaviour
    {
        [SerializeField] Texture2D atlas;
        [SerializeField] TextAsset frames;
        [SerializeField] TextAsset[] routes;
        public SkyCanvas Display { get; private set; }
        public Flight Run { get; private set; }
        public Postbook Book { get; private set; }
        public Route[] Routes { get; private set; }
        public Route Current => Routes[Index];
        public Postmark Record => Book.stages[Index];
        public bool HasRelay => Record.relay != null && Record.relay.Fits(Current);
        public Page Page { get; private set; }
        public int Index { get; private set; }
        public bool Last => Index == routes.Length - 1;
        public float Clock { get; private set; }
        public bool Muted => audioBank.Muted;
        public bool Left { get; private set; }
        public bool Right { get; private set; }
        public bool Fire { get; private set; }
        public bool Jump { get; private set; }
        public bool JustUnlocked { get; private set; }
        public bool Cruise { get; private set; }
        public int LetterPage { get; private set; }
        bool jumpQueued;
        float accumulator;
        ChipAudio audioBank;
        Page helpFrom, letterFrom;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Routes = System.Array.ConvertAll(routes, r => JsonUtility.FromJson<Route>(r.text));
            Book = Postbook.Load(Routes.Length);
            Index = Book.current;
            audioBank = new ChipAudio(gameObject);
            var ui = new GameObject("FCG Display", typeof(RectTransform), typeof(Canvas));
            ui.transform.SetParent(transform, false);
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var layer = new GameObject("Playfield", typeof(RectTransform));
            layer.transform.SetParent(ui.transform, false);
            var rect = (RectTransform)layer.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            Display = layer.AddComponent<SkyCanvas>();
            Display.Initialize(atlas, frames, this);
            RefreshMenu();
        }

        void StartRoute(bool restart)
        {
            if (restart) Record.relay = null;
            Book.current = Index;
            Book.Save();
            Run = new Flight(Current, Record.relay);
            Run.Sound += audioBank.Play;
            Cruise = false;
            Page = Page.Play;
            jumpQueued = false;
            accumulator = 0;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Page == Page.Play) { Page = Page.Pause; RefreshMenu(); }
        }

        void OnApplicationFocus(bool focused) => OnApplicationPause(!focused);
        void OnDestroy() => audioBank?.Dispose();

        void Update()
        {
            Display.Layout(Screen.width, Screen.height, Screen.safeArea);
            var before = Page;
            bool cancel = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
            Left = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            Right = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            Fire = Input.GetKey(KeyCode.J);
            Jump = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.K) || Input.GetKey(KeyCode.UpArrow);
            if (Input.GetKeyDown(KeyCode.M)) audioBank.Toggle();
            if (Page == Page.Play)
            {
                if (Input.GetKeyDown(KeyCode.C)) Cruise = !Cruise;
                jumpQueued |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.UpArrow);
                if (cancel) OnApplicationPause(true);
            }
            else if (cancel) Act(Command.Back);
            else if (confirm) Act(Display.Primary);
            else if (Input.GetKeyDown(KeyCode.Tab) && Page != Page.Help) Act(Command.Map);
            else if ((Page == Page.Map || Page == Page.Result) && Input.GetKeyDown(KeyCode.L)) Act(Command.Read);
            else if (Page == Page.Mailbox)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) Act(Command.Older);
                if (Input.GetKeyDown(KeyCode.RightArrow)) Act(Command.Newer);
            }
            else if (Page == Page.Map)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) Select(Index - 1);
                if (Input.GetKeyDown(KeyCode.RightArrow)) Select(Index + 1);
            }
            else if (Page == Page.Title && Input.GetKeyDown(KeyCode.H)) Act(Command.Help);
            else if ((Page == Page.Pause || Page == Page.Brief || Page == Page.Result) && Input.GetKeyDown(KeyCode.R)) Act(Command.Restart);

            if (before == Page)
            {
                if (Input.touchCount == 0 && Input.GetMouseButton(0))
                    Pointer(Input.mousePosition, Input.GetMouseButtonDown(0));
                for (int i = 0; i < Input.touchCount && Page == before; i++)
                {
                    Touch t = Input.GetTouch(i);
                    if (t.phase != TouchPhase.Canceled && t.phase != TouchPhase.Ended)
                        Pointer(t.position, t.phase == TouchPhase.Began);
                }
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, .08f);
            if (Page != Page.Pause && Page != Page.Result) Clock += dt;
            if (Page == Page.Play && before == Page.Play)
            {
                accumulator += dt;
                if (Left || Right) Cruise = false;
                while (accumulator >= Flight.StepSeconds && Run.State == Phase.Playing)
                {
                    int previous = Run.Checkpoint;
                    float x = Run.X;
                    Run.Step(Cruise ? Run.CruiseDirection : (Right ? 1 : 0) - (Left ? 1 : 0), jumpQueued, Fire || Cruise, Jump);
                    if (Run.X < x - 5) Cruise = false;
                    jumpQueued = false;
                    accumulator -= Flight.StepSeconds;
                    if (Run.Checkpoint != previous)
                    {
                        Record.relay = RelayPoint.Capture(Run);
                        Book.Save();
                    }
                }
                if (Run.State != Phase.Playing) Finish();
            }
            else jumpQueued = false;
            bool onRoute = Page == Page.Play || Page == Page.Pause || Page == Page.Result;
            audioBank.Score(onRoute ? (Run.InArena ? 3 : Index / 4) : 0, Page == Page.Pause || Page == Page.Result);
            Display.SetVerticesDirty();
        }

        void Finish()
        {
            bool bonus = Book.Bonus;
            if (Run.State == Phase.Delivered) Book.Deliver(Index, Run);
            else if (HasRelay) Record.relay.hits = Run.Hits;
            JustUnlocked = Book.Bonus && !bonus;
            Book.Save();
            Page = Page.Result;
            RefreshMenu();
        }

        void Select(int i)
        {
            if (i < 0 || i >= Routes.Length || Index == i) return;
            Index = i;
            RefreshMenu();
        }

        void RefreshMenu()
        {
            if (Display == null) return;
            Display.BuildMenu();
            Display.SetVerticesDirty();
        }

        void Act(Command command)
        {
            if (command == Command.None) return;
            audioBank.Play(Cue.Confirm);
            switch (command)
            {
                case Command.Begin: Index = Book.current; Page = Page.Brief; break;
                case Command.Home: Page = Page.Title; Index = Book.current; break;
                case Command.Help: helpFrom = Page; Page = Page.Help; break;
                case Command.Map: Page = Page.Map; break;
                case Command.Brief: if (Index <= Book.Unlocked) Page = Page.Brief; break;
                case Command.Depart: StartRoute(false); break;
                case Command.Restart: StartRoute(true); break;
                case Command.Resume: Page = Page.Play; break;
                case Command.Next: Index++; Page = Page.Brief; break;
                case Command.End: Page = Page.Ending; break;
                case Command.Bonus: Page = Page.Bonus; break;
                case Command.Read: letterFrom = Page; LetterPage = Index; Page = Page.Mailbox; break;
                case Command.Older: LetterPage = (LetterPage + Routes.Length - 1) % Routes.Length; break;
                case Command.Newer: LetterPage = (LetterPage + 1) % Routes.Length; break;
                case Command.Back:
                    if (Page == Page.Pause) Page = Page.Play;
                    else if (Page == Page.Help) Page = helpFrom;
                    else if (Page == Page.Mailbox) Page = letterFrom;
                    else if (Page == Page.Map || Page == Page.Title) { Page = Page.Title; Index = Book.current; }
                    else Page = Page.Map;
                    break;
            }
            RefreshMenu();
        }

        void Pointer(Vector2 screen, bool pressed)
        {
            Vector2 point = Display.LogicalPoint(screen);
            if (pressed && Vector2.Distance(point, Display.Menu) < 23)
            {
                if (Page == Page.Play) OnApplicationPause(true);
                else audioBank.Toggle();
                return;
            }
            if (Page != Page.Play)
            {
                if (!pressed) return;
                int node = Page == Page.Map ? Display.NodeAt(point) : -1;
                if (node >= 0)
                {
                    if (node == Index) Act(Command.Brief);
                    else Select(node);
                }
                else Act(Display.ButtonAt(point));
                return;
            }
            if (pressed && Mathf.Abs(point.x - Display.CruiseKey.x) < 54 && Mathf.Abs(point.y - Display.CruiseKey.y) < 19)
                Cruise = !Cruise;
            else if (Vector2.Distance(point, Display.LeftKey) < 37 || Vector2.Distance(point, Display.RightKey) < 37)
            {
                if (point.x < (Display.LeftKey.x + Display.RightKey.x) / 2) Left = true;
                else Right = true;
            }
            else if (Vector2.Distance(point, Display.AKey) < 36)
            {
                Jump = true;
                jumpQueued |= pressed;
            }
            else if (Vector2.Distance(point, Display.BKey) < 36) Fire = true;
        }
    }
}
