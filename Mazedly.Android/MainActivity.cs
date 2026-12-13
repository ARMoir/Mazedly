using Android.App;
using Android.OS;
using Android.Hardware;
using Android.Content;
using Android.Runtime;
using Android.Widget;
using System.Collections.Generic;
using System.Text;

using System.Linq;
using System;

using Android.Content.PM;
using Android.Views;
using Android.Graphics;
using System.Threading.Tasks;
using System.Net;
using Android.Content.Res;
using Android.Util;

namespace Mazedly
{
    [Activity(Label = "@string/app_name", Theme = "@android:style/Theme.Material.Light.DarkActionBar", MainLauncher = true, Exported = true, Icon = "@mipmap/ic_launcher", ScreenOrientation = ScreenOrientation.Portrait)]
    public class MainActivity : Activity, ISensorEventListener
    {

        private SensorManager sensors;
        private Sensor accelerometer;
        private Handler gameHandler;
        private Action gameTick;
        private Chronometer gameClock;
        private long pausedAt;
        private bool running;
        private ISharedPreferences Prefs => GetSharedPreferences(PackageName + ".xamarinessentials", FileCreationMode.Private);

        protected override void OnResume()
        {
            base.OnResume();
            if (pausedAt > 0 && gameClock != null)
                gameClock.Base += SystemClock.ElapsedRealtime() - pausedAt;
            pausedAt = 0;
            Globals.Direction = "";
            running = true;
            if (accelerometer != null)
                sensors.RegisterListener(this, accelerometer, SensorDelay.Game);
            gameClock?.Start();
            if (gameTick != null) gameHandler.Post(gameTick);
        }

        protected override void OnPause()
        {
            running = false;
            if (gameTick != null) gameHandler.RemoveCallbacks(gameTick);
            sensors?.UnregisterListener(this);
            gameClock?.Stop();
            pausedAt = SystemClock.ElapsedRealtime();
            base.OnPause();
        }

        protected override void OnDestroy()
        {
            running = false;
            if (gameTick != null) gameHandler.RemoveCallbacks(gameTick);
            gameHandler?.Dispose();
            base.OnDestroy();
        }

        public void OnAccuracyChanged(Sensor sensor, SensorStatus accuracy) { }

        public override bool OnCreateOptionsMenu(IMenu menu)
        {
            MenuInflater.Inflate(Resource.Menu.menu_main, menu);
            return true;
        }

        public override bool OnOptionsItemSelected(IMenuItem item)
        {
            string MenuItem = item.TitleFormatted?.ToString() ?? "";

            if (MenuItem == "About")
            {
                var Version = PackageManager.GetPackageInfo(PackageName, 0).VersionName;
                Android.App.AlertDialog.Builder builder = new Android.App.AlertDialog.Builder(this);
                builder.SetTitle("About Mazedly");
                builder.SetMessage(Version + (Char)10 + "Created by Alex Moir" + (Char)10 + "Alex@Moir.pw" + (Char)10);
                Android.App.AlertDialog dialog = builder.Create();
                dialog.Show();
            }

            if (MenuItem == "Reset")
            {
                Globals.Reset = true;
            }

            if (MenuItem == "Invert")
            {
                if(Globals.Invert)
                {
                    Globals.Invert = false;
                }
                else
                {
                    Globals.Invert = true;
                }
            }

            if (MenuItem == "Clear Best")
            {

                Globals.ClearScore = true;

            }

            if (MenuItem == "Clear Level")
            {

                Globals.ClearLevel = true;

            }

            return true;
        }

        protected override void OnCreate(Bundle savedInstanceState)
        {
            //Creat Set View
            base.OnCreate(savedInstanceState);
            this.Window.SetFlags(WindowManagerFlags.KeepScreenOn, WindowManagerFlags.KeepScreenOn);
            SetContentView(Resource.Layout.activity_main);

            //Get Controls
            TextView MazeView = FindViewById<TextView>(Resource.Id.MazeView);
            TextView MazeBack = FindViewById<TextView>(Resource.Id.MazeBack);
            TextView TextTime = FindViewById<TextView>(Resource.Id.TextTime);
            TextView HighScoreText = FindViewById<TextView>(Resource.Id.HighScoreText);
            TextView HighScore = FindViewById<TextView>(Resource.Id.HighScore);
            TextView LevelText = FindViewById<TextView>(Resource.Id.LevelText);
            TextView Level = FindViewById<TextView>(Resource.Id.Level);
            RelativeLayout Layout = FindViewById<RelativeLayout>(Resource.Id.Layout);
            Chronometer Time = FindViewById<Chronometer>(Resource.Id.Time);
            LinearLayout TimeToolBar = FindViewById<LinearLayout>(Resource.Id.TimeToolBar);

            //Set Font an Color
            Android.Graphics.Typeface Font = Android.Graphics.Typeface.CreateFromAsset(Assets, "PxPlus_TandyNew_225-2y.ttf");
            MazeView.Typeface = Font;
            MazeBack.Typeface = Font;
            Time.Typeface = Font;
            TextTime.Typeface = Font;
            HighScoreText.Typeface = Font;
            HighScore.Typeface = Font;
            LevelText.Typeface = Font;
            Level.Typeface = Font;

            SetColors();
            Layout.SetBackgroundColor(Globals.Color1);
            MazeView.SetTextColor(Globals.Color2);
            TimeToolBar.SetBackgroundColor(Globals.Color2);
            Time.SetTextColor(Globals.Color4);
            TextTime.SetTextColor(Globals.Color4);
            HighScoreText.SetTextColor(Globals.Color4);
            HighScore.SetTextColor(Globals.Color4);
            LevelText.SetTextColor(Globals.Color4);
            Level.SetTextColor(Globals.Color4);
            MazeBack.SetTextColor(Globals.Color3);

            // Fit the original 49-column, 31-row Tandy grid.
            var headers = new TextView[] { TextTime, Time, HighScoreText, HighScore, LevelText, Level };
            foreach (var header in headers) header.SetTextSize(ComplexUnitType.Sp, 14);
            MazeView.IncludeFontPadding = false;
            MazeBack.IncludeFontPadding = false;
            MazeView.SetHorizontallyScrolling(true);
            MazeBack.SetHorizontallyScrolling(true);
            Layout.LayoutChange += (sender, args) =>
            {
                if (Layout.Width <= 0 || Layout.Height <= 0) return;
                using var measure = new Paint();
                measure.SetTypeface(Font);
                measure.TextSize = 100;
                float glyphWidth = measure.MeasureText("╬");
                float lineHeight = measure.FontSpacing;
                if (glyphWidth <= 0 || lineHeight <= 0) return;
                float availableHeight = Math.Max(1, Layout.Height - Math.Max(TimeToolBar.Height, (int)(48 * Resources.DisplayMetrics.Density)) - 4);
                float px = Math.Max(1, Math.Min((Layout.Width - 4) * 100f / (49 * glyphWidth), availableHeight * 100f / (31 * lineHeight)));
                if (Math.Abs(MazeView.TextSize - px) > 0.1f)
                {
                    MazeView.SetTextSize(ComplexUnitType.Px, px);
                    MazeBack.SetTextSize(ComplexUnitType.Px, px);
                }
            };
            Globals.MazeList.Clear();
            //Create Maze
            var Maze = new Maze(16, 10);
            Maze.Build();

            //Set Vars
            bool Win = false;
            bool BRB = false;
            bool BLB = false;
            bool TRB = false;
            int Start = (int)(Globals.MazeList[0].Length);
            int Position = Start + 1;

            string MazeData = "";
            Globals.MazeList.ForEach(Item => MazeData = MazeData + Item);
            List<string> MazeChar = new List<string>();
            MazeChar.AddRange(MazeData.Select(Chars => Chars.ToString()));
            List<string> ActionChar = new List<string>(MazeChar);
            for (int i = 0; i < ActionChar.Count; i++)
            {
                if (ActionChar[i] == "╬" || ActionChar[i] == "║" || ActionChar[i] == "═")
                {
                    ActionChar[i] = " ";
                }
            }

            int BR = (int)(MazeChar.Count - (Start + 2));
            int BL = (int)(MazeChar.Count - ((Start * 2) - 2));
            int TR = (int)((Start * 2) - 3);

            //Set Char Position
            ActionChar[BR] = "§";
            ActionChar[BL] = "§";
            ActionChar[TR] = "§";
            ActionChar[Position] = "☺";

            var Display = new StringBuilder();
            Display.Clear();
            MazeChar.ForEach(Item => Display.Append(Item));
            MazeView.Text = Display.ToString();

            var DisplayBack = new StringBuilder();
            DisplayBack.Clear();
            ActionChar.ForEach(Item => DisplayBack.Append(Item));
            MazeBack.Text = DisplayBack.ToString();

            //Prefrences
            string HighScoreValue = Prefs.GetString("HighScore", "0");
            HighScore.Text = HighScoreValue + "s";
            string LevelValue = Prefs.GetString("Level", "1");
            Level.Text = LevelValue;

            Time.Base = SystemClock.ElapsedRealtime();
            Time.Start();

            Action Reseting = () =>
            {
                Time.Stop();
                Time.Text = "00:00";
                Time.Base = SystemClock.ElapsedRealtime();
                Time.Start();

                Win = false;
                BRB = false;
                BLB = false;
                TRB = false;

                Globals.Reset = false;
                
                SetColors();
                Layout.SetBackgroundColor(Globals.Color1);
                TimeToolBar.SetBackgroundColor(Globals.Color2);
                MazeView.SetTextColor(Globals.Color2);
                TextTime.SetTextColor(Globals.Color4);
                Time.SetTextColor(Globals.Color4);
                HighScoreText.SetTextColor(Globals.Color4);
                HighScore.SetTextColor(Globals.Color4);
                LevelText.SetTextColor(Globals.Color4);
                Level.SetTextColor(Globals.Color4);
                MazeBack.SetTextColor(Globals.Color3);

                Globals.MazeList.Clear();
                MazeChar.Clear();
                ActionChar.Clear();
                Display.Clear();
                DisplayBack.Clear();
                Position = Start + 1;
                MazeData = "";
                MazeView.Text = "";

                Maze = new Maze(16, 10);
                Maze.Build();

                Globals.MazeList.ForEach(Item => MazeData = MazeData + Item);
                MazeChar.AddRange(MazeData.Select(Chars => Chars.ToString()));
                ActionChar = new List<string>(MazeChar);
                for (int i = 0; i < ActionChar.Count; i++)
                {
                    if (ActionChar[i] == "╬" || ActionChar[i] == "║" || ActionChar[i] == "═")
                    {
                        ActionChar[i] = " ";
                    }
                }

                ActionChar[BR] = "§";
                ActionChar[BL] = "§";
                ActionChar[TR] = "§";
                ActionChar[Position] = "☺";

                MazeChar.ForEach(Item => Display.Append(Item));
                MazeView.Text = Display.ToString();
                DisplayBack.Clear();
                ActionChar.ForEach(Item => DisplayBack.Append(Item));
                MazeBack.Text = DisplayBack.ToString();
            };

            sensors = GetSystemService(SensorService) as SensorManager;
            accelerometer = sensors?.GetDefaultSensor(SensorType.Accelerometer);
            gameHandler = new Handler(Looper.MainLooper);
            gameClock = Time;
            if (accelerometer == null)
                Toast.MakeText(this, "This game requires an accelerometer.", ToastLength.Long).Show();

            gameTick = () =>
            {
                if (!running) return;
                if (Globals.Reset) Reseting();
                int target = Position;
                switch (Globals.Direction)
                {
                    case "D": target++; break;
                    case "S": target += Start; break;
                    case "A": target--; break;
                    case "W": target -= Start; break;
                }
                if (target >= 0 && target < MazeChar.Count && MazeChar[target] == " ")
                {
                    ActionChar[Position] = " ";
                    Position = target;
                }
                ActionChar[Position] = "☺";
                if (Position == BR) BRB = true;
                if (Position == BL) BLB = true;
                if (Position == TR) TRB = true;
                Win = BRB && BLB && TRB;
                if (Globals.ClearScore)
                {
                    HighScoreValue = "0";
                    Prefs.Edit().PutString("HighScore", HighScoreValue).Apply();
                    HighScore.Text = HighScoreValue + "s";
                    Globals.ClearScore = false;
                }
                if (Globals.ClearLevel)
                {
                    LevelValue = "1";
                    Prefs.Edit().PutString("Level", LevelValue).Apply();
                    Level.Text = LevelValue;
                    Globals.ClearLevel = false;
                }
                if (Win)
                {
                    Time.Stop();
                    int NewScore = Math.Max(1, (int)((SystemClock.ElapsedRealtime() - Time.Base) / 1000));
                    int.TryParse(HighScore.Text.TrimEnd('s'), out int OldScore);
                    int.TryParse(Level.Text, out int previousLevel);
                    int LevelValueInt = Math.Max(1, previousLevel) + 1;
                    Level.Text = LevelValueInt.ToString();
                    Prefs.Edit().PutString("Level", Level.Text).Apply();
                    if (NewScore < OldScore || OldScore == 0)
                    {
                        HighScore.Text = NewScore + "s";
                        Prefs.Edit().PutString("HighScore", NewScore.ToString()).Apply();
                        Toast.MakeText(this, NewScore + "s New Best!", ToastLength.Long).Show();
                    }
                    else Toast.MakeText(this, "Level " + LevelValueInt, ToastLength.Long).Show();
                    Reseting();
                }
                else
                {
                    DisplayBack.Clear();
                    ActionChar.ForEach(Item => DisplayBack.Append(Item));
                    MazeBack.Text = DisplayBack.ToString();
                }
                if (running) gameHandler.PostDelayed(gameTick, Globals.Speed);
            };
        }

        public void OnSensorChanged(SensorEvent e)
        {
            //Get Accelerometer Data
            if (e?.Values == null || e.Values.Count < 3) return;
            int X = (int)(e.Values[0] / 9.80665f * 20);
            int Y = (int)(e.Values[1] / 9.80665f * 20);
            int Z = (int)(e.Values[2] / 9.80665f * 20);

            //Find Largest
            int xABS = Math.Abs(X);
            int yABS = Math.Abs(Y);
            int zABS = Math.Abs(Z);

            //Account for Orenetation 
            if (zABS > yABS)
            {
                zABS = 0;
            }
            else
            {
                yABS = 0;
            }

            //if (Y > 10 && Z > 10)
            //{
            //    Y = Y * -1;
            //}

            Globals.Largest = (Math.Max(Math.Max(xABS, yABS), zABS));

            if (Globals.Largest == 0) { Globals.Direction = ""; return; }
            SetSpeed();

            //Invert
            if (Globals.Invert)
            {
                X = X * -1;
                Y = Y * -1;
                Z = Z * -1;
            }

            //Deturmin Direction
            string XYZ = "";
            string WSAD = "";

            if (Globals.Largest == xABS)
            {
                XYZ = "X";
            }
            if (Globals.Largest == yABS)
            {
                XYZ = "Y";
            }
            if (Globals.Largest == zABS)
            {
                XYZ = "Z";
            }

            if (XYZ == "X")
            {
                if (X > 0)
                {
                    WSAD = "A";
                }
                else
                {
                    WSAD = "D";
                }
            }
            if (XYZ == "Z")
            {
                if (Z > 0)
                {
                    WSAD = "W";
                }
                else
                {
                    WSAD = "S";
                }
            }
            if (XYZ == "Y")
            {
                if (Y > 0)
                {
                    WSAD = "S";
                }
                else
                {
                    WSAD = "W";
                }
            }

            Globals.Direction = WSAD;
        }

        public void SetSpeed()
        {
            //Set Speed
            switch (Math.Clamp(Globals.Largest, 1, 14))
            {
                case 14:
                    Globals.Speed = 50;
                    break;

                case 13:
                    Globals.Speed = 100;
                    break;

                case 12:
                    Globals.Speed = 150;
                    break;

                case 11:
                    Globals.Speed = 200;
                    break;

                case 10:
                    Globals.Speed = 250;
                    break;

                case 9:
                    Globals.Speed = 300;
                    break;

                case 8:
                    Globals.Speed = 350;
                    break;

                case 7:
                    Globals.Speed = 400;
                    break;

                case 6:
                    Globals.Speed = 450;
                    break;

                case 5:
                    Globals.Speed = 500;
                    break;

                case 4:
                    Globals.Speed = 550;
                    break;

                case 3:
                    Globals.Speed = 600;
                    break;

                case 2:
                    Globals.Speed = 650;
                    break;

                case 1:
                    Globals.Speed = 700;
                    break;
            }
        }

        public void SetColors()
        {
            Globals.Color1 = Android.Graphics.Color.ParseColor("#" + (Guid.NewGuid().ToString()).Substring(0, 6));
            Globals.Color2 = Android.Graphics.Color.Argb(255, 255 - Globals.Color1.R, 255 - Globals.Color1.G, 255 - Globals.Color1.B);

            int R3; int G3; int B3;
            if (Globals.Color1.R >= 128){R3 = Globals.Color1.R - 128;}
            else{R3 = Globals.Color1.R + 128;}
            if (Globals.Color1.G >= 128){G3 = Globals.Color1.G - 128;}
            else{G3 = Globals.Color1.G + 128;}
            if (Globals.Color1.B >= 128){B3 = Globals.Color1.B - 128;}
            else{B3 = Globals.Color1.B + 128;}

            Globals.Color3 = Android.Graphics.Color.Argb(255, R3, G3, B3);

            int R4; int G4; int B4;
            if (Globals.Color2.R >= 128) { R4 = Globals.Color2.R - 128; }
            else { R4 = Globals.Color2.R + 128; }
            if (Globals.Color2.G >= 128) { G4 = Globals.Color2.G - 128; }
            else { G4 = Globals.Color2.G + 128; }
            if (Globals.Color2.B >= 128) { B4 = Globals.Color2.B - 128; }
            else { B4 = Globals.Color2.B + 128; }

            Globals.Color4 = Android.Graphics.Color.Argb(255, R4, G4, B4);
        }

    }

    public static class Globals
    {
        public static List<string> MazeList { get; set; } = new List<String>();
        public static string Direction { get; set; } = "";
        public static int Speed { get; set; } = 300;
        public static int Largest { get; set; } = 0;
        public static bool Reset { get; set; } = false;
        public static bool Invert { get; set; } = false;
        public static bool ClearScore { get; set; } = false;
        public static bool ClearLevel { get; set; } = false;
        public static Android.Graphics.Color Color1 { get; set; } = Android.Graphics.Color.Black;
        public static Android.Graphics.Color Color2 { get; set; } = Android.Graphics.Color.Black;
        public static Android.Graphics.Color Color3 { get; set; } = Android.Graphics.Color.Black;
        public static Android.Graphics.Color Color4 { get; set; } = Android.Graphics.Color.Black;
    }

    // Maze generator adapted from Rosetta Code's C# Maze generation example.
    // https://rosettacode.org/wiki/Maze_generation
    // Also reproduced at https://stackoverflow.com/questions/31809510/
    // Original example authors credited via the Rosetta Code page history.
    public static class Extensions
    {
        public static IEnumerable<T> Shuffle<T>(this IEnumerable<T> source, Random rng)
        {
            var e = source.ToArray();
            for (var i = e.Length - 1; i >= 0; i--)
            {
                var swapIndex = rng.Next(i + 1);
                yield return e[swapIndex];
                e[swapIndex] = e[i];
            }
        }

        public static CellState OppositeWall(this CellState orig)
        {
            return (CellState)(((int)orig >> 2) | ((int)orig << 2)) & CellState.Initial;
        }

        public static bool HasFlag(this CellState cs, CellState flag)
        {
            return ((int)cs & (int)flag) != 0;
        }
    }

    [Flags]
    public enum CellState
    {
        Top = 1,
        Right = 2,
        Bottom = 4,
        Left = 8,
        Visited = 128,
        Initial = Top | Right | Bottom | Left,
    }

    public struct RemoveWallAction
    {
        public System.Drawing.Point Neighbour;
        public CellState Wall;
    }

    public class Maze
    {
        private readonly CellState[,] _cells;
        private readonly int _width;
        private readonly int _height;
        private readonly Random _rng;



        public Maze(int width, int height)
        {
            _width = width;
            _height = height;
            _cells = new CellState[width, height];
            for (var x = 0; x < width; x++)
                for (var y = 0; y < height; y++)
                    _cells[x, y] = CellState.Initial;
            _rng = new Random();
            VisitCell(_rng.Next(width), _rng.Next(height));
        }

        public CellState this[int x, int y]
        {
            get { return _cells[x, y]; }
            set { _cells[x, y] = value; }
        }

        public IEnumerable<RemoveWallAction> GetNeighbours(System.Drawing.Point p)
        {
            if (p.X > 0) yield return new RemoveWallAction { Neighbour = new System.Drawing.Point(p.X - 1, p.Y), Wall = CellState.Left };
            if (p.Y > 0) yield return new RemoveWallAction { Neighbour = new System.Drawing.Point(p.X, p.Y - 1), Wall = CellState.Top };
            if (p.X < _width - 1) yield return new RemoveWallAction { Neighbour = new System.Drawing.Point(p.X + 1, p.Y), Wall = CellState.Right };
            if (p.Y < _height - 1) yield return new RemoveWallAction { Neighbour = new System.Drawing.Point(p.X, p.Y + 1), Wall = CellState.Bottom };
        }

        public void VisitCell(int x, int y)
        {
            this[x, y] |= CellState.Visited;
            foreach (var p in GetNeighbours(new System.Drawing.Point(x, y)).Shuffle(_rng).Where(z => !(this[z.Neighbour.X, z.Neighbour.Y].HasFlag(CellState.Visited))))
            {
                this[x, y] -= p.Wall;
                this[p.Neighbour.X, p.Neighbour.Y] -= p.Wall.OppositeWall();
                VisitCell(p.Neighbour.X, p.Neighbour.Y);
            }
        }

        public void Build()
        {
            var firstLine = string.Empty;
            for (var y = 0; y < _height; y++)
            {
                var sbTop = new StringBuilder();
                var sbMid = new StringBuilder();
                for (var x = 0; x < _width; x++)
                {
                    sbTop.Append(this[x, y].HasFlag(CellState.Top) ? "╬══" : "╬  ");
                    sbMid.Append(this[x, y].HasFlag(CellState.Left) ? "║  " : "   ");
                }
                if (firstLine == string.Empty)
                    firstLine = sbTop.ToString();
                Globals.MazeList.Add(sbTop + "╬" + System.Environment.NewLine);
                Globals.MazeList.Add(sbMid + "║" + System.Environment.NewLine);
                Globals.MazeList.Add(sbMid + "║" + System.Environment.NewLine);
            }
            Globals.MazeList.Add(firstLine + "╬");
        }
    }
}