using UnityEngine;

namespace FCG.SkyRelay
{
    public enum Page { Title, Help, Play, Pause, Result }

    public sealed class SkyGame : MonoBehaviour
    {
        [SerializeField] Texture2D atlas;
        [SerializeField] TextAsset frames;
        [SerializeField] TextAsset[] routes;
        public SkyCanvas Display { get; private set; }
        public Flight Run { get; private set; }
        public Page Page { get; private set; }
        public int Index { get; private set; }
        public bool Last => Index == routes.Length - 1;
        public float Clock { get; private set; }
        public bool Muted => audioBank.Muted;
        public bool Left { get; private set; }
        public bool Right { get; private set; }
        public bool Fire { get; private set; }
        public bool Jump { get; private set; }
        bool jumpQueued;
        float accumulator;
        ChipAudio audioBank;

        void Awake()
        {
            Application.targetFrameRate = 60;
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
        }

        void StartRoute(int index)
        {
            Index = index;
            Run = new Flight(JsonUtility.FromJson<Route>(routes[index].text));
            Run.Sound += audioBank.Play;
            Page = Page.Play;
            jumpQueued = false;
            accumulator = 0;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Page == Page.Play) Page = Page.Pause;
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
            if (Page == Page.Play)
            {
                jumpQueued |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.UpArrow);
                if (cancel) Page = Page.Pause;
            }
            else if (cancel) Page = Page == Page.Pause ? Page.Play : Page.Title;
            else if (confirm) Primary();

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
                while (accumulator >= Flight.StepSeconds)
                {
                    Run.Step((Right ? 1 : 0) - (Left ? 1 : 0), jumpQueued, Fire);
                    jumpQueued = false;
                    accumulator -= Flight.StepSeconds;
                }
                if (Run.State != Phase.Playing) Page = Page.Result;
            }
            else jumpQueued = false;
            Display.SetVerticesDirty();
        }

        void Primary()
        {
            audioBank.Play(Cue.Confirm);
            switch (Page)
            {
                case Page.Title: StartRoute(0); break;
                case Page.Help: Page = Page.Title; break;
                case Page.Pause: Page = Page.Play; break;
                case Page.Result: StartRoute(Run.State == Phase.Failed ? Index : Last ? 0 : Index + 1); break;
            }
        }

        void Pointer(Vector2 screen, bool pressed)
        {
            Vector2 point = Display.LogicalPoint(screen);
            if (pressed && Vector2.Distance(point, Display.Menu) < 23)
            {
                if (Page == Page.Play) Page = Page.Pause;
                else audioBank.Toggle();
                return;
            }
            if (Page == Page.Play)
            {
                if (Vector2.Distance(point, Display.LeftKey) < 37 || Vector2.Distance(point, Display.RightKey) < 37)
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
                return;
            }
            if (!pressed) return;
            float offset = Mathf.Abs(point.x - Display.Width / 2);
            if (offset < 84 && Mathf.Abs(point.y - Display.ActionY) < 23) Primary();
            else if (offset < 69 && Mathf.Abs(point.y - Display.SecondaryY) < 16 && Page != Page.Help)
                Page = Page == Page.Title ? Page.Help : Page.Title;
            else if (Page == Page.Pause && offset < 69 && Mathf.Abs(point.y - 242) < 15) StartRoute(Index);
        }
    }
}
