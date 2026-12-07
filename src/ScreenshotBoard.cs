using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace ScreenshotBoard
{
    public class HotkeyPreset
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public uint Modifiers { get; set; }
        public uint Vk { get; set; }
    }

    public class SizePreset
    {
        public int Id { get; set; }
        public string Label { get; set; }
        public int Columns { get; set; }
        public double MinHeight { get; set; }
        public double MaxHeight { get; set; }
        public bool AllowFullSpan { get; set; }
        public bool ShowTimeOverlay { get; set; }
    }

    public class AppSettings
    {
        public double Left { get; set; }
        public double Top { get; set; }
        public string FolderPath { get; set; }
        public string HotkeyId { get; set; }
        public int SizeMode { get; set; }
        public bool IsPinned { get; set; }
        public HashSet<string> PinnedFiles { get; set; }

        public AppSettings()
        {
            Left = double.NaN;
            Top = double.NaN;
            FolderPath = "";
            HotkeyId = "alt_x";
            SizeMode = 1;
            IsPinned = false;
            PinnedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        private static string SettingsPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ScreenshotBoard");
                return Path.Combine(dir, "settings.json");
            }
        }

        public static AppSettings Load()
        {
            var s = new AppSettings { FolderPath = ScreenshotFolders.DefaultPath() };
            try
            {
                if (!File.Exists(SettingsPath)) return s;
                string json = File.ReadAllText(SettingsPath, Encoding.UTF8);

                var mLeft = Regex.Match(json, "\"left\"\\s*:\\s*([-0-9.]+)");
                double l;
                if (mLeft.Success && double.TryParse(mLeft.Groups[1].Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out l))
                    s.Left = l;

                var mTop = Regex.Match(json, "\"top\"\\s*:\\s*([-0-9.]+)");
                double t;
                if (mTop.Success && double.TryParse(mTop.Groups[1].Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out t))
                    s.Top = t;

                var mFolder = Regex.Match(json, "\"folderPath\"\\s*:\\s*\"([^\"]*)\"");
                if (mFolder.Success)
                {
                    string fp = Regex.Unescape(mFolder.Groups[1].Value);
                    if (!string.IsNullOrWhiteSpace(fp) && Directory.Exists(fp))
                        s.FolderPath = fp;
                }

                var mHk = Regex.Match(json, "\"hotkeyId\"\\s*:\\s*\"([^\"]*)\"");
                if (mHk.Success && !string.IsNullOrWhiteSpace(mHk.Groups[1].Value))
                    s.HotkeyId = mHk.Groups[1].Value;

                var mSize = Regex.Match(json, "\"sizeMode\"\\s*:\\s*([0-3])");
                int sz;
                if (mSize.Success && int.TryParse(mSize.Groups[1].Value, out sz))
                    s.SizeMode = sz;

                var mPin = Regex.Match(json, "\"isPinned\"\\s*:\\s*(true|false)");
                if (mPin.Success)
                    s.IsPinned = mPin.Groups[1].Value == "true";

                var mPinnedArr = Regex.Match(json, "\"pinnedFiles\"\\s*:\\s*\\[(.*?)\\]", RegexOptions.Singleline);
                if (mPinnedArr.Success)
                {
                    var items = Regex.Matches(mPinnedArr.Groups[1].Value, "\"((?:\\\\.|[^\"\\\\])*)\"");
                    foreach (Match m in items)
                    {
                        string path = Regex.Unescape(m.Groups[1].Value);
                        if (!string.IsNullOrWhiteSpace(path))
                            s.PinnedFiles.Add(path);
                    }
                }
            }
            catch { }
            return s;
        }

        private static string EscapeJson(string s)
        {
            return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        public void Save()
        {
            try
            {
                string leftStr = double.IsNaN(Left) ? "null" : Left.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                string topStr = double.IsNaN(Top) ? "null" : Top.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                string hk = (HotkeyId ?? "alt_x").Replace("\"", "");
                string pinStr = IsPinned ? "true" : "false";

                var sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendLine("  \"left\": " + leftStr + ",");
                sb.AppendLine("  \"top\": " + topStr + ",");
                sb.AppendLine("  \"folderPath\": \"" + EscapeJson(FolderPath) + "\",");
                sb.AppendLine("  \"hotkeyId\": \"" + hk + "\",");
                sb.AppendLine("  \"sizeMode\": " + SizeMode + ",");
                sb.AppendLine("  \"isPinned\": " + pinStr + ",");
                sb.Append("  \"pinnedFiles\": [");
                var arr = PinnedFiles.ToList();
                for (int i = 0; i < arr.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append("\"" + EscapeJson(arr[i]) + "\"");
                }
                sb.AppendLine("]");
                sb.AppendLine("}");
                string path = SettingsPath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temporaryPath = path + ".tmp";
                File.WriteAllText(temporaryPath, sb.ToString(), Encoding.UTF8);
                if (File.Exists(path)) File.Replace(temporaryPath, path, null);
                else File.Move(temporaryPath, path);
            }
            catch { }
        }
    }

    public class ScreenshotItem : INotifyPropertyChanged
    {
        public string FilePath { get; set; }
        public string FileName { get; set; }
        public DateTime ModifiedUtc { get; set; }
        public string TimeLabel { get; set; }
        public double TemplateRatio { get; set; }
        public bool IsBanner { get; set; }

        private bool _isPhotoPinned;
        public bool IsPhotoPinned
        {
            get { return _isPhotoPinned; }
            set
            {
                if (_isPhotoPinned != value)
                {
                    _isPhotoPinned = value;
                    Notify("IsPhotoPinned");
                    Notify("PinGlyph");
                    Notify("PinBg");
                    Notify("PinFg");
                    Notify("PinOpacity");
                }
            }
        }

        public string PinGlyph { get { return _isPhotoPinned ? "\uE840" : "\uE718"; } }
        public Brush PinBg
        {
            get
            {
                return _isPhotoPinned
                    ? new SolidColorBrush(Color.FromArgb(220, 37, 99, 235))
                    : new SolidColorBrush(Color.FromArgb(165, 20, 20, 24));
            }
        }
        public Brush PinFg
        {
            get
            {
                return _isPhotoPinned
                    ? Brushes.White
                    : new SolidColorBrush(Color.FromRgb(215, 215, 215));
            }
        }
        public double PinOpacity { get { return _isPhotoPinned ? 1.0 : 0.72; } }

        private Visibility _timeVisibility = Visibility.Visible;
        public Visibility TimeVisibility
        {
            get { return _timeVisibility; }
            set
            {
                if (_timeVisibility != value)
                {
                    _timeVisibility = value;
                    Notify("TimeVisibility");
                }
            }
        }

        private BitmapSource _thumbnail;
        public BitmapSource Thumbnail
        {
            get { return _thumbnail; }
            set
            {
                _thumbnail = value;
                Notify("Thumbnail");
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void Notify(string name)
        {
            var h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }

        public void ClassifyRatio(double rawRatio)
        {
            if (rawRatio >= 2.60) { TemplateRatio = 2.80; IsBanner = true; }
            else if (rawRatio >= 2.05) { TemplateRatio = 2.20; IsBanner = true; }
            else if (rawRatio >= 1.65) { TemplateRatio = 1.78; IsBanner = false; }
            else if (rawRatio >= 1.38) { TemplateRatio = 1.50; IsBanner = false; }
            else if (rawRatio >= 1.15) { TemplateRatio = 1.28; IsBanner = false; }
            else if (rawRatio >= 0.88) { TemplateRatio = 1.00; IsBanner = false; }
            else if (rawRatio >= 0.68) { TemplateRatio = 0.78; IsBanner = false; }
            else if (rawRatio >= 0.48) { TemplateRatio = 0.58; IsBanner = false; }
            else { TemplateRatio = 0.45; IsBanner = false; }
        }
    }

    public class MasonryPanel : Panel
    {
        private const double Gap = 7.0;

        public static readonly DependencyProperty ColumnsProperty =
            DependencyProperty.Register("Columns", typeof(int), typeof(MasonryPanel),
                new FrameworkPropertyMetadata(2, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

        public static readonly DependencyProperty MinCardHeightProperty =
            DependencyProperty.Register("MinCardHeight", typeof(double), typeof(MasonryPanel),
                new FrameworkPropertyMetadata(62.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

        public static readonly DependencyProperty MaxCardHeightProperty =
            DependencyProperty.Register("MaxCardHeight", typeof(double), typeof(MasonryPanel),
                new FrameworkPropertyMetadata(180.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

        public static readonly DependencyProperty AllowFullSpanProperty =
            DependencyProperty.Register("AllowFullSpan", typeof(bool), typeof(MasonryPanel),
                new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

        public int Columns { get { return (int)GetValue(ColumnsProperty); } set { SetValue(ColumnsProperty, value); } }
        public double MinCardHeight { get { return (double)GetValue(MinCardHeightProperty); } set { SetValue(MinCardHeightProperty, value); } }
        public double MaxCardHeight { get { return (double)GetValue(MaxCardHeightProperty); } set { SetValue(MaxCardHeightProperty, value); } }
        public bool AllowFullSpan { get { return (bool)GetValue(AllowFullSpanProperty); } set { SetValue(AllowFullSpanProperty, value); } }

        private ScreenshotItem GetItem(UIElement child)
        {
            var fe = child as FrameworkElement;
            return fe != null ? fe.DataContext as ScreenshotItem : null;
        }

        private double ComputeHeight(ScreenshotItem item, double cardWidth)
        {
            double ratio = (item != null && item.TemplateRatio > 0.1) ? item.TemplateRatio : 1.33;
            double h = (cardWidth / ratio) + 6.0;
            if (h < MinCardHeight) h = MinCardHeight;
            if (h > MaxCardHeight) h = MaxCardHeight;
            return Math.Round(h);
        }

        private static int FindShortestColumn(double[] cols)
        {
            int best = 0;
            double min = cols[0];
            for (int i = 1; i < cols.Length; i++)
            {
                if (cols[i] < min) { min = cols[i]; best = i; }
            }
            return best;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            int colCount = Math.Max(1, Columns);
            double width = double.IsInfinity(availableSize.Width) ? 350.0 : Math.Max(200.0, availableSize.Width);
            double colWidth = Math.Max(52.0, (width - Gap * (colCount - 1)) / colCount);
            double[] colY = new double[colCount];

            foreach (UIElement child in InternalChildren)
            {
                var item = GetItem(child);
                bool fullSpan = AllowFullSpan && colCount <= 2 && item != null && item.IsBanner;
                if (fullSpan)
                {
                    double y = colY.Max();
                    double h = Math.Min(110.0, ComputeHeight(item, width));
                    child.Measure(new Size(width, h));
                    double nextY = y + h + Gap;
                    for (int i = 0; i < colCount; i++) colY[i] = nextY;
                }
                else
                {
                    int col = FindShortestColumn(colY);
                    double h = ComputeHeight(item, colWidth);
                    child.Measure(new Size(colWidth, h));
                    colY[col] += h + Gap;
                }
            }

            return new Size(width, colY.Max());
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            int colCount = Math.Max(1, Columns);
            double width = Math.Max(200.0, finalSize.Width);
            double colWidth = Math.Max(52.0, (width - Gap * (colCount - 1)) / colCount);
            double[] colY = new double[colCount];

            foreach (UIElement child in InternalChildren)
            {
                var item = GetItem(child);
                bool fullSpan = AllowFullSpan && colCount <= 2 && item != null && item.IsBanner;
                if (fullSpan)
                {
                    double y = colY.Max();
                    double h = Math.Min(110.0, ComputeHeight(item, width));
                    child.Arrange(new Rect(0, y, width, h));
                    double nextY = y + h + Gap;
                    for (int i = 0; i < colCount; i++) colY[i] = nextY;
                }
                else
                {
                    int col = FindShortestColumn(colY);
                    double h = ComputeHeight(item, colWidth);
                    double x = col * (colWidth + Gap);
                    child.Arrange(new Rect(x, colY[col], colWidth, h));
                    colY[col] += h + Gap;
                }
            }

            return new Size(width, colY.Max());
        }
    }

    internal static class NativeWin
    {
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_WIN = 0x0008;
        public const uint MOD_NOREPEAT = 0x4000;

        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        public const int DWMWCP_ROUND = 2;
        public const int DWMSBT_TRANSIENTWINDOW = 3;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        public static extern short VkKeyScan(char ch);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("psapi.dll")]
        public static extern bool EmptyWorkingSet(IntPtr hProcess);

        public static void TrimMemory()
        {
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                EmptyWorkingSet(Process.GetCurrentProcess().Handle);
            }
            catch { }
        }

        public static uint ResolveOKeyVk()
        {
            short scan = VkKeyScan('ö');
            if (scan != -1)
            {
                uint vk = (uint)(scan & 0xFF);
                if (vk != 0) return vk;
            }
            return 0xBF;
        }

        public static List<HotkeyPreset> GetPresets()
        {
            return new List<HotkeyPreset>
            {
                new HotkeyPreset { Id = "alt_x", Label = "Alt+X", Modifiers = MOD_ALT, Vk = 0x58 },
                new HotkeyPreset { Id = "alt_q", Label = "Alt+Q", Modifiers = MOD_ALT, Vk = 0x51 },
                new HotkeyPreset { Id = "win_tilde", Label = "Win+\"", Modifiers = MOD_WIN, Vk = 0xC0 },
                new HotkeyPreset { Id = "alt_tilde", Label = "Alt+\"", Modifiers = MOD_ALT, Vk = 0xC0 },
                new HotkeyPreset { Id = "win_o", Label = "Win+Ö", Modifiers = MOD_WIN, Vk = ResolveOKeyVk() }
            };
        }

        public static List<SizePreset> GetSizePresets()
        {
            return new List<SizePreset>
            {
                new SizePreset { Id = 0, Label = Ui.Text("Büyük", "Large"), Columns = 1, MinHeight = 96, MaxHeight = 240, AllowFullSpan = true, ShowTimeOverlay = true },
                new SizePreset { Id = 1, Label = Ui.Text("Orta", "Medium"), Columns = 2, MinHeight = 62, MaxHeight = 180, AllowFullSpan = true, ShowTimeOverlay = true },
                new SizePreset { Id = 2, Label = Ui.Text("Küçük", "Small"), Columns = 3, MinHeight = 46, MaxHeight = 136, AllowFullSpan = false, ShowTimeOverlay = false },
                new SizePreset { Id = 3, Label = Ui.Text("Çok Küçük", "Extra small"), Columns = 4, MinHeight = 38, MaxHeight = 104, AllowFullSpan = false, ShowTimeOverlay = false }
            };
        }

        public static void ApplyWindows11Style(IntPtr hwnd)
        {
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                int corner = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));
                int backdrop = DWMSBT_TRANSIENTWINDOW;
                DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
            }
            catch { }
        }
    }

    public class MainWindow : Window
    {
        private const int HOTKEY_ID = 0x574F;
        private const int PAGE_SIZE = 50;
        private static readonly HashSet<string> ImageExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp"
        };

        private readonly AppSettings _settings;
        private readonly List<HotkeyPreset> _presets;
        private readonly List<SizePreset> _sizePresets;
        private HotkeyPreset _activePreset;
        private SizePreset _activeSize;
        private readonly ObservableCollection<ScreenshotItem> _visibleItems = new ObservableCollection<ScreenshotItem>();
        private List<FileInfo> _allFiles = new List<FileInfo>();
        private int _loadedCount = 0;
        private bool _isLoadingMore = false;
        private int _loadGeneration = 0;
        private bool _showSavedOnly = false;
        private bool _trimmedWhileHidden = false;

        private HwndSource _hwndSource;
        private Forms.NotifyIcon _trayIcon;
        private Forms.ToolStripMenuItem _trayToggleItem;
        private FileSystemWatcher _watcher;
        private DispatcherTimer _watchDebounce;
        private DispatcherTimer _toastTimer;
        private DispatcherTimer _idleTrimTimer;

        private TextBlock _countBadge;
        private TextBlock _shortcutText;
        private TextBlock _sizeText;
        private Border _savedBtn;
        private TextBlock _savedText;
        private Button _pinBtn;
        private Button _folderButton;
        private TextBlock _emptyHint;
        private Border _toastBorder;
        private TextBlock _toastText;
        private ScrollViewer _scrollViewer;
        private ItemsControl _gridControl;
        private MasonryPanel _masonryPanel;

        private Point _dragStartPoint;
        private ScreenshotItem _dragCandidate;
        private ScreenshotItem _pendingClickItem;
        private DispatcherTimer _singleClickTimer;
        private DateTime _lastClickUtc = DateTime.MinValue;
        private string _lastClickPath = null;
        private bool _isDraggingItem;
        private bool _handledDoubleClick;
        private bool _suppressAutoHide = false;
        private bool _allowClose = false;

        public MainWindow()
        {
            _settings = AppSettings.Load();
            _presets = NativeWin.GetPresets();
            _sizePresets = NativeWin.GetSizePresets();
            _activePreset = _presets.FirstOrDefault(p => p.Id == _settings.HotkeyId) ?? _presets[0];
            _activeSize = _sizePresets.FirstOrDefault(s => s.Id == _settings.SizeMode) ?? _sizePresets[1];

            ApplyModernResources();
            BuildUi();
            SetupTrayIcon();
            SetupWatcher();

            _singleClickTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            _singleClickTimer.Tick += (s, e) =>
            {
                _singleClickTimer.Stop();
                var item = _pendingClickItem;
                _pendingClickItem = null;
                if (item != null && File.Exists(item.FilePath))
                    CopyImageToClipboard(item.FilePath);
            };

            _idleTrimTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
            _idleTrimTimer.Tick += (s, e) =>
            {
                _idleTrimTimer.Stop();
                if (!IsVisible)
                {
                    Interlocked.Increment(ref _loadGeneration);
                    _loadedCount = 0;
                    _allFiles = new List<FileInfo>();
                    _isLoadingMore = false;
                    _visibleItems.Clear();
                    _trimmedWhileHidden = true;
                    NativeWin.TrimMemory();
                }
            };

            SourceInitialized += OnSourceInitialized;
            Closing += OnWindowClosing;
            Deactivated += OnWindowDeactivated;
            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) HidePanel();
            };

        }

        private void ApplyModernResources()
        {
            string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='ModernThumb' TargetType='Thumb'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='IsTabStop' Value='False'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Thumb'>
          <Border x:Name='ThumbBar' Background='#666666' CornerRadius='2' Margin='1,0,1,0' Opacity='0.5'/>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='ThumbBar' Property='Opacity' Value='0.88'/>
              <Setter TargetName='ThumbBar' Property='Background' Value='#8E8E8E'/>
            </Trigger>
            <Trigger Property='IsDragging' Value='True'>
              <Setter TargetName='ThumbBar' Property='Opacity' Value='1'/>
              <Setter TargetName='ThumbBar' Property='Background' Value='#B0B0B0'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='ScrollBar'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Width' Value='5'/>
    <Setter Property='MinWidth' Value='5'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Grid Background='Transparent' Margin='0,4,2,4'>
            <Track x:Name='PART_Track' IsDirectionReversed='True'>
              <Track.DecreaseRepeatButton>
                <RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/>
              </Track.DecreaseRepeatButton>
              <Track.Thumb>
                <Thumb Style='{StaticResource ModernThumb}'/>
              </Track.Thumb>
              <Track.IncreaseRepeatButton>
                <RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/>
              </Track.IncreaseRepeatButton>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='ContextMenu'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='HasDropShadow' Value='True'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ContextMenu'>
          <Border Background='#2B2B2B' BorderBrush='#484848' BorderThickness='1' CornerRadius='8' Padding='4'>
            <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='Separator'>
    <Setter Property='Height' Value='1'/>
    <Setter Property='Margin' Value='6,3,6,3'/>
    <Setter Property='Background' Value='#3D3D3D'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Separator'>
          <Border Height='1' Background='{TemplateBinding Background}'/>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='MenuItem'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Foreground' Value='#EDEDED'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Padding' Value='10,6,12,6'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='MenuItem'>
          <Grid>
            <Border x:Name='ItemBd' Background='Transparent' CornerRadius='5' Padding='{TemplateBinding Padding}'>
              <Grid>
                <Grid.ColumnDefinitions>
                  <ColumnDefinition Width='*'/>
                  <ColumnDefinition Width='Auto'/>
                </Grid.ColumnDefinitions>
                <ContentPresenter Grid.Column='0' ContentSource='Header' RecognizesAccessKey='True' VerticalAlignment='Center'/>
                <TextBlock x:Name='Arrow' Grid.Column='1' Text='&#xE76C;' FontFamily='Segoe MDL2 Assets' FontSize='9' Foreground='#999999' VerticalAlignment='Center' Margin='14,0,0,0' Visibility='Collapsed'/>
              </Grid>
            </Border>
            <Popup x:Name='PART_Popup' Placement='Right' HorizontalOffset='2' IsOpen='{TemplateBinding IsSubmenuOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
              <Border Background='#2B2B2B' BorderBrush='#484848' BorderThickness='1' CornerRadius='8' Padding='4'>
                <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>
              </Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='Role' Value='SubmenuHeader'>
              <Setter TargetName='Arrow' Property='Visibility' Value='Visible'/>
            </Trigger>
            <Trigger Property='IsHighlighted' Value='True'>
              <Setter TargetName='ItemBd' Property='Background' Value='#22FFFFFF'/>
              <Setter Property='Foreground' Value='#FFFFFF'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Foreground' Value='#777777'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='Win11IconBtn' TargetType='Button'>
    <Setter Property='Width' Value='26'/>
    <Setter Property='Height' Value='26'/>
    <Setter Property='Foreground' Value='#D8D8D8'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='BorderThickness' Value='0'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FontFamily' Value='Segoe MDL2 Assets'/>
    <Setter Property='FontSize' Value='11.5'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='Bd' Background='{TemplateBinding Background}' CornerRadius='5'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='Bd' Property='Background' Value='#1CFFFFFF'/>
              <Setter Property='Foreground' Value='#FFFFFF'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='Bd' Property='Background' Value='#2EFFFFFF'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='Win11CloseBtn' TargetType='Button' BasedOn='{StaticResource Win11IconBtn}'>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='Bd' Background='{TemplateBinding Background}' CornerRadius='5'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='Bd' Property='Background' Value='#C42B1C'/>
              <Setter Property='Foreground' Value='#FFFFFF'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='Bd' Property='Background' Value='#A02014'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";
            var rd = (ResourceDictionary)XamlReader.Parse(xaml);
            Resources.MergedDictionaries.Add(rd);
        }

        private void BuildUi()
        {
            Title = Ui.AppName;
            Width = 386;
            Height = 496;
            MinWidth = 330;
            MinHeight = 320;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            ShowInTaskbar = false;
            Topmost = true;
            Background = new SolidColorBrush(Color.FromArgb(215, 32, 32, 32));
            Foreground = Brushes.White;

            var chrome = new WindowChrome
            {
                CaptionHeight = 0,
                CornerRadius = new CornerRadius(10),
                GlassFrameThickness = new Thickness(-1),
                ResizeBorderThickness = new Thickness(5),
                UseAeroCaptionButtons = false
            };
            WindowChrome.SetWindowChrome(this, chrome);

            var rootBorder = new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromArgb(55, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(Color.FromArgb(228, 32, 32, 32))
            };

            var rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Compact single-row Win11 header
            var header = new Border
            {
                Padding = new Thickness(10, 5, 6, 5),
                Background = new SolidColorBrush(Color.FromArgb(14, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Cursor = Cursors.SizeAll
            };
            header.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { DragMove(); SavePosition(); }
                    catch { }
                }
            };

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            leftRow.Children.Add(new TextBlock
            {
                Text = Ui.Text("Pano", "Board"),
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(243, 243, 243)),
                VerticalAlignment = VerticalAlignment.Center
            });

            _countBadge = new TextBlock
            {
                Text = "",
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(150, 150, 150)),
                Margin = new Thickness(5, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            leftRow.Children.Add(_countBadge);

            // Kaydedilenler toggle button
            _savedText = new TextBlock
            {
                Text = Ui.Text("Kaydedilenler", "Saved"),
                FontSize = 10,
                Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220))
            };
            _savedBtn = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 1.5, 6, 1.5),
                Margin = new Thickness(7, 0, 0, 0),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = Ui.Text("Pinlenmiş (kaydedilen) görselleri göster", "Show saved screenshots"),
                Child = _savedText
            };
            _savedBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                ToggleSavedFilter();
            };
            leftRow.Children.Add(_savedBtn);

            // 4-level size pill
            _sizeText = new TextBlock
            {
                Text = _activeSize.Label,
                FontSize = 10,
                Foreground = new SolidColorBrush(Color.FromRgb(215, 215, 215))
            };
            var sizeBtn = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(36, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(5, 1.5, 5, 1.5),
                Margin = new Thickness(5, 0, 0, 0),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = Ui.Text("Görsel boyutunu değiştir (Büyük / Orta / Küçük / Çok Küçük)", "Change thumbnail size (Large / Medium / Small / Extra small)"),
                Child = _sizeText
            };
            sizeBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                CycleSizeMode();
            };
            leftRow.Children.Add(sizeBtn);

            // Compact shortcut pill
            _shortcutText = new TextBlock
            {
                Text = _activePreset.Label,
                FontSize = 9.5,
                Foreground = new SolidColorBrush(Color.FromRgb(175, 175, 175))
            };
            var shortcutBtn = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(18, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(28, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(4, 1.5, 4, 1.5),
                Margin = new Thickness(5, 0, 0, 0),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = Ui.Text("Kısayolu değiştir", "Change the shortcut"),
                Child = _shortcutText
            };
            shortcutBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                CycleHotkeyPreset();
            };
            leftRow.Children.Add(shortcutBtn);

            Grid.SetColumn(leftRow, 0);
            headerGrid.Children.Add(leftRow);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _pinBtn = new Button { Content = "\uE718", Style = (Style)FindResource("Win11IconBtn") };
            _pinBtn.Click += (s, e) => TogglePin();
            UpdatePinVisual();

            var folderBtn = _folderButton = new Button
            {
                Content = "\uED25",
                ToolTip = Ui.Text("Klasör seç (", "Choose folder (") + ShortenPath(_settings.FolderPath) + ")",
                Style = (Style)FindResource("Win11IconBtn"),
                Margin = new Thickness(1, 0, 0, 0)
            };
            folderBtn.Click += (s, e) => PickFolder();

            var refreshBtn = new Button
            {
                Content = "\uE72C",
                ToolTip = Ui.Text("Yenile", "Refresh"),
                Style = (Style)FindResource("Win11IconBtn"),
                Margin = new Thickness(1, 0, 0, 0)
            };
            refreshBtn.Click += (s, e) => RefreshFiles();

            var closeBtn = new Button
            {
                Content = "\uE8BB",
                ToolTip = Ui.Text("Kapat (Esc)", "Hide (Esc)"),
                Style = (Style)FindResource("Win11CloseBtn"),
                Margin = new Thickness(1, 0, 0, 0)
            };
            closeBtn.Click += (s, e) => HidePanel();

            btnPanel.Children.Add(_pinBtn);
            btnPanel.Children.Add(folderBtn);
            btnPanel.Children.Add(refreshBtn);
            btnPanel.Children.Add(closeBtn);
            Grid.SetColumn(btnPanel, 1);
            headerGrid.Children.Add(btnPanel);

            header.Child = headerGrid;
            Grid.SetRow(header, 0);
            rootGrid.Children.Add(header);

            // Body
            var contentGrid = new Grid();
            _scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(8, 8, 5, 8)
            };
            _scrollViewer.ScrollChanged += OnScrollChanged;

            var panelFactory = new FrameworkElementFactory(typeof(MasonryPanel));
            panelFactory.AddHandler(FrameworkElement.LoadedEvent, new RoutedEventHandler((s, e) =>
            {
                _masonryPanel = s as MasonryPanel;
                if (_masonryPanel != null) _masonryPanel.VerticalAlignment = VerticalAlignment.Top;
                ApplySizeModeToPanel();
            }));

            _gridControl = new ItemsControl
            {
                ItemsSource = _visibleItems,
                ItemsPanel = new ItemsPanelTemplate(panelFactory),
                ItemTemplate = CreateCardTemplate(),
                VerticalAlignment = VerticalAlignment.Top
            };

            _scrollViewer.Content = _gridControl;
            contentGrid.Children.Add(_scrollViewer);

            _emptyHint = new TextBlock
            {
                Text = Ui.Text("Bu klasörde ekran görüntüsü bulunamadı.", "No screenshots found in this folder."),
                Foreground = new SolidColorBrush(Color.FromRgb(155, 155, 155)),
                FontSize = 12,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            contentGrid.Children.Add(_emptyHint);

            _toastText = new TextBlock
            {
                Text = "",
                Foreground = Brushes.White,
                FontSize = 11.5,
                FontWeight = FontWeights.Medium
            };
            _toastBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(242, 42, 42, 42)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(110, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 5, 10, 5),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false,
                Child = _toastText
            };
            contentGrid.Children.Add(_toastBorder);

            Grid.SetRow(contentGrid, 1);
            rootGrid.Children.Add(contentGrid);

            rootBorder.Child = rootGrid;
            rootBorder.ContextMenu = BuildBackgroundContextMenu();
            Content = rootBorder;

            UpdateSavedButtonVisual();
            RestoreOrDefaultPosition();
        }

        private ContextMenu BuildBackgroundContextMenu()
        {
            var cm = new ContextMenu();
            cm.Opened += (s, e) => { _suppressAutoHide = true; };
            cm.Closed += (s, e) => { _suppressAutoHide = false; };

            var openFolder = new MenuItem { Header = Ui.Text("Klasörde Göster", "Show in folder") };
            openFolder.Click += (s, e) => ShowInExplorer(null);
            cm.Items.Add(openFolder);

            var pickFolder = new MenuItem { Header = Ui.Text("Klasör Seç...", "Choose folder…") };
            pickFolder.Click += (s, e) => PickFolder();
            cm.Items.Add(pickFolder);

            var refresh = new MenuItem { Header = Ui.Text("Yenile", "Refresh") };
            refresh.Click += (s, e) => RefreshFiles();
            cm.Items.Add(refresh);
            return cm;
        }

        private void OnCardRightClick(object sender, MouseButtonEventArgs e)
        {
            var fe = sender as FrameworkElement;
            var item = fe != null ? fe.DataContext as ScreenshotItem : null;
            if (item == null) return;

            e.Handled = true;
            var cm = new ContextMenu();
            cm.Opened += (s, ev) => { _suppressAutoHide = true; };
            cm.Closed += (s, ev) => { _suppressAutoHide = false; };

            var pinItem = new MenuItem { Header = item.IsPhotoPinned ? Ui.Text("Kaydedilenlerden Kaldır", "Remove from saved") : Ui.Text("Kaydedilenlere Pinle", "Save screenshot") };
            pinItem.Click += (s, ev) => TogglePhotoPin(item);
            cm.Items.Add(pinItem);

            var showItem = new MenuItem { Header = Ui.Text("Klasörde Göster", "Show in folder") };
            showItem.Click += (s, ev) => ShowInExplorer(item.FilePath);
            cm.Items.Add(showItem);

            var openItem = new MenuItem { Header = Ui.Text("Görüntüleyicide Aç", "Open in viewer") };
            openItem.Click += (s, ev) => OpenInDefaultViewer(item.FilePath);
            cm.Items.Add(openItem);

            var copyItem = new MenuItem { Header = Ui.Text("Panoya Kopyala", "Copy to clipboard") };
            copyItem.Click += (s, ev) => CopyImageToClipboard(item.FilePath);
            cm.Items.Add(copyItem);

            cm.PlacementTarget = fe;
            cm.IsOpen = true;
        }

        private void ShowInExplorer(string filePath)
        {
            try
            {
                if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
                    Process.Start("explorer.exe", "/select,\"" + filePath + "\"");
                else if (Directory.Exists(_settings.FolderPath))
                    Process.Start("explorer.exe", "\"" + _settings.FolderPath + "\"");
                if (!_settings.IsPinned)
                    HidePanel();
            }
            catch
            {
                ShowToast(Ui.Text("Klasör açılamadı", "Could not open the folder"));
            }
        }

        private DataTemplate CreateCardTemplate()
        {
            var dt = new DataTemplate(typeof(ScreenshotItem));

            var card = new FrameworkElementFactory(typeof(Border));
            card.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            card.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(44, 44, 44)));
            card.SetValue(Border.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(74, 74, 74)));
            card.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            card.SetValue(Border.PaddingProperty, new Thickness(2));
            card.SetValue(Border.CursorProperty, Cursors.Hand);
            card.SetValue(UIElement.ClipToBoundsProperty, true);
            card.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(OnCardMouseDown));
            card.AddHandler(UIElement.PreviewMouseMoveEvent, new MouseEventHandler(OnCardMouseMove));
            card.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent, new MouseButtonEventHandler(OnCardMouseUp));
            card.AddHandler(UIElement.PreviewMouseRightButtonUpEvent, new MouseButtonEventHandler(OnCardRightClick));
            card.AddHandler(UIElement.MouseEnterEvent, new MouseEventHandler((s, e) =>
            {
                var b = s as Border;
                if (b != null)
                {
                    b.BorderBrush = new SolidColorBrush(Color.FromRgb(225, 225, 225));
                    b.Background = new SolidColorBrush(Color.FromRgb(54, 54, 54));
                }
            }));
            card.AddHandler(UIElement.MouseLeaveEvent, new MouseEventHandler((s, e) =>
            {
                var b = s as Border;
                if (b != null)
                {
                    b.BorderBrush = new SolidColorBrush(Color.FromRgb(74, 74, 74));
                    b.Background = new SolidColorBrush(Color.FromRgb(44, 44, 44));
                }
            }));

            var innerClip = new FrameworkElementFactory(typeof(Border));
            innerClip.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            innerClip.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(24, 24, 24)));
            innerClip.SetValue(UIElement.ClipToBoundsProperty, true);

            var grid = new FrameworkElementFactory(typeof(Grid));

            var img = new FrameworkElementFactory(typeof(Image));
            img.SetBinding(Image.SourceProperty, new System.Windows.Data.Binding("Thumbnail"));
            img.SetValue(Image.StretchProperty, Stretch.UniformToFill);
            img.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
            grid.AppendChild(img);

            // Top-right Pin (Raptiye) button on each photo
            var pinBadge = new FrameworkElementFactory(typeof(Border));
            pinBadge.SetValue(FrameworkElement.TagProperty, "PhotoPinBtn");
            pinBadge.SetValue(Border.WidthProperty, 22.0);
            pinBadge.SetValue(Border.HeightProperty, 22.0);
            pinBadge.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            pinBadge.SetValue(Border.HorizontalAlignmentProperty, HorizontalAlignment.Right);
            pinBadge.SetValue(Border.VerticalAlignmentProperty, VerticalAlignment.Top);
            pinBadge.SetValue(Border.MarginProperty, new Thickness(0, 4, 4, 0));
            pinBadge.SetValue(Border.CursorProperty, Cursors.Hand);
            pinBadge.SetValue(FrameworkElement.ToolTipProperty, Ui.Text("Kaydedilenlere pinle / kaldır", "Save or remove screenshot"));
            pinBadge.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("PinBg"));
            pinBadge.SetBinding(UIElement.OpacityProperty, new System.Windows.Data.Binding("PinOpacity"));
            pinBadge.AddHandler(UIElement.MouseLeftButtonDownEvent, new MouseButtonEventHandler(OnPhotoPinClick));
            pinBadge.AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler((s, e) => { e.Handled = true; }));

            var pinGlyph = new FrameworkElementFactory(typeof(TextBlock));
            pinGlyph.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("PinGlyph"));
            pinGlyph.SetBinding(TextBlock.ForegroundProperty, new System.Windows.Data.Binding("PinFg"));
            pinGlyph.SetValue(TextBlock.FontFamilyProperty, new FontFamily("Segoe MDL2 Assets"));
            pinGlyph.SetValue(TextBlock.FontSizeProperty, 10.5);
            pinGlyph.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            pinGlyph.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            pinBadge.AppendChild(pinGlyph);
            grid.AppendChild(pinBadge);

            // Timestamp pill (bottom-left)
            var overlay = new FrameworkElementFactory(typeof(Border));
            overlay.SetValue(Border.VerticalAlignmentProperty, VerticalAlignment.Bottom);
            overlay.SetValue(Border.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            overlay.SetValue(Border.MarginProperty, new Thickness(4, 0, 4, 4));
            overlay.SetValue(Border.PaddingProperty, new Thickness(5, 1.5, 5, 1.5));
            overlay.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            overlay.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromArgb(185, 14, 14, 14)));
            overlay.SetBinding(UIElement.VisibilityProperty, new System.Windows.Data.Binding("TimeVisibility"));

            var label = new FrameworkElementFactory(typeof(TextBlock));
            label.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("TimeLabel"));
            label.SetValue(TextBlock.FontSizeProperty, 9.5);
            label.SetValue(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(230, 230, 230)));
            label.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            overlay.AppendChild(label);

            grid.AppendChild(overlay);
            innerClip.AppendChild(grid);
            card.AppendChild(innerClip);
            dt.VisualTree = card;
            return dt;
        }

        private void OnPhotoPinClick(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            _singleClickTimer.Stop();
            _pendingClickItem = null;
            _dragCandidate = null;
            var fe = sender as FrameworkElement;
            var item = fe != null ? fe.DataContext as ScreenshotItem : null;
            if (item != null)
                TogglePhotoPin(item);
        }

        private void TogglePhotoPin(ScreenshotItem item)
        {
            if (item == null) return;
            if (_settings.PinnedFiles.Contains(item.FilePath))
            {
                _settings.PinnedFiles.Remove(item.FilePath);
                item.IsPhotoPinned = false;
                ShowToast(Ui.Text("Kaydedilenlerden kaldırıldı", "Removed from saved"));
                if (_showSavedOnly)
                    _visibleItems.Remove(item);
            }
            else
            {
                _settings.PinnedFiles.Add(item.FilePath);
                item.IsPhotoPinned = true;
                ShowToast(Ui.Text("Kaydedilenlere pinlendi", "Screenshot saved"));
            }
            _settings.Save();
            UpdateSavedButtonVisual();
            if (_showSavedOnly && _visibleItems.Count == 0)
            {
                _emptyHint.Text = Ui.Text("Henüz pinlenmiş görsel yok.\nGörsellerin sağ üstündeki raptiye simgesine tıkla.", "No saved screenshots yet.\nClick the pin in the top-right corner of a screenshot.");
                _emptyHint.Visibility = Visibility.Visible;
            }
        }

        private void ToggleSavedFilter()
        {
            _showSavedOnly = !_showSavedOnly;
            UpdateSavedButtonVisual();
            RefreshFiles();
        }

        private void UpdateSavedButtonVisual()
        {
            if (_savedBtn == null || _savedText == null) return;
            int cnt = _settings.PinnedFiles.Count;
            _savedText.Text = cnt > 0 ? (Ui.Text("Kaydedilenler (", "Saved (") + cnt + ")") : Ui.Text("Kaydedilenler", "Saved");
            if (_showSavedOnly)
            {
                _savedBtn.Background = new SolidColorBrush(Color.FromArgb(95, 37, 99, 235));
                _savedBtn.BorderBrush = new SolidColorBrush(Color.FromArgb(180, 96, 165, 250));
                _savedText.Foreground = Brushes.White;
            }
            else
            {
                _savedBtn.Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255));
                _savedBtn.BorderBrush = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255));
                _savedText.Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220));
            }
        }

        private void TogglePin()
        {
            _settings.IsPinned = !_settings.IsPinned;
            _settings.Save();
            UpdatePinVisual();
            ShowToast(_settings.IsPinned ? Ui.Text("Pano sabitlendi", "Board pinned") : Ui.Text("Sabitleme kaldırıldı", "Board unpinned"));
        }

        private void UpdatePinVisual()
        {
            if (_pinBtn == null) return;
            if (_settings.IsPinned)
            {
                _pinBtn.Content = "\uE840";
                _pinBtn.Background = new SolidColorBrush(Color.FromArgb(65, 96, 165, 250));
                _pinBtn.Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253));
                _pinBtn.ToolTip = Ui.Text("Sabitlendi — kaldırmak için tıkla", "Pinned. Click to unpin.");
            }
            else
            {
                _pinBtn.Content = "\uE718";
                _pinBtn.Background = Brushes.Transparent;
                _pinBtn.Foreground = new SolidColorBrush(Color.FromRgb(216, 216, 216));
                _pinBtn.ToolTip = Ui.Text("Sabitle (açık kalsın)", "Pin to keep open");
            }
        }

        private void CycleSizeMode()
        {
            int next = (_activeSize.Id + 1) % _sizePresets.Count;
            _activeSize = _sizePresets[next];
            _settings.SizeMode = _activeSize.Id;
            _settings.Save();
            _sizeText.Text = _activeSize.Label;
            ApplySizeModeToPanel();
            ShowToast(Ui.Text("Boyut: ", "Size: ") + _activeSize.Label);
        }

        private void ApplySizeModeToPanel()
        {
            Visibility vis = _activeSize.ShowTimeOverlay ? Visibility.Visible : Visibility.Collapsed;
            foreach (var it in _visibleItems)
                it.TimeVisibility = vis;

            if (_masonryPanel != null)
            {
                _masonryPanel.Columns = _activeSize.Columns;
                _masonryPanel.MinCardHeight = _activeSize.MinHeight;
                _masonryPanel.MaxCardHeight = _activeSize.MaxHeight;
                _masonryPanel.AllowFullSpan = _activeSize.AllowFullSpan;
                _masonryPanel.InvalidateMeasure();
            }
        }

        private void OnWindowDeactivated(object sender, EventArgs e)
        {
            if (!_settings.IsPinned && !_suppressAutoHide && !_isDraggingItem && IsVisible)
                HidePanel();
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            var helper = new WindowInteropHelper(this);
            NativeWin.ApplyWindows11Style(helper.Handle);

            _hwndSource = HwndSource.FromHwnd(helper.Handle);
            if (_hwndSource != null)
            {
                _hwndSource.AddHook(WndProc);
                RegisterActiveHotkey();
            }

        }

        private void RegisterActiveHotkey()
        {
            try
            {
                var helper = new WindowInteropHelper(this);
                if (helper.Handle == IntPtr.Zero) return;
                NativeWin.UnregisterHotKey(helper.Handle, HOTKEY_ID);
                bool ok = NativeWin.RegisterHotKey(helper.Handle, HOTKEY_ID, _activePreset.Modifiers | NativeWin.MOD_NOREPEAT, _activePreset.Vk);
                _shortcutText.Text = _activePreset.Label;
                if (_trayToggleItem != null)
                    _trayToggleItem.Text = Ui.Text("Panoyu Aç / Kapat (", "Show or hide board (") + _activePreset.Label + ")";
                if (_trayIcon != null)
                    _trayIcon.Text = Ui.AppName + " (" + _activePreset.Label + ")";
                if (!ok)
                {
                    string message = _activePreset.Label + Ui.Text(" kullanımda. Tepsi menüsünden başka bir kısayol seç.", " is in use. Choose another shortcut from the tray menu.");
                    if (IsVisible) ShowToast(message);
                    else if (_trayIcon != null) _trayIcon.ShowBalloonTip(3500, Ui.AppName, message, Forms.ToolTipIcon.Warning);
                }
            }
            catch { }
        }

        private void CycleHotkeyPreset()
        {
            int idx = _presets.FindIndex(p => p.Id == _activePreset.Id);
            _activePreset = _presets[(idx + 1) % _presets.Count];
            _settings.HotkeyId = _activePreset.Id;
            _settings.Save();
            RegisterActiveHotkey();
            ShowToast(Ui.Text("Kısayol: ", "Shortcut: ") + _activePreset.Label);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeWin.WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                TogglePanel();
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void TogglePanel()
        {
            if (IsVisible && Opacity > 0.5)
                HidePanel();
            else
                ShowPanel();
        }

        internal void ShowPanel()
        {
            _idleTrimTimer.Stop();
            if (_watcher == null) RestartWatcher();
            ClampToScreen();
            Opacity = 1;
            Show();
            Activate();
            var helper = new WindowInteropHelper(this);
            NativeWin.ApplyWindows11Style(helper.Handle);
            NativeWin.SetForegroundWindow(helper.Handle);
            if (_trimmedWhileHidden || _visibleItems.Count == 0)
            {
                _trimmedWhileHidden = false;
                RefreshFiles();
            }
        }

        private void HidePanel()
        {
            _singleClickTimer.Stop();
            _pendingClickItem = null;
            SavePosition();
            Hide();
            _idleTrimTimer.Stop();
            _idleTrimTimer.Start();
        }

        private void RestoreOrDefaultPosition()
        {
            var work = SystemParameters.WorkArea;
            if (!double.IsNaN(_settings.Left) && !double.IsNaN(_settings.Top))
            {
                Left = _settings.Left;
                Top = _settings.Top;
                ClampToScreen();
            }
            else
            {
                Left = work.Right - Width - 18;
                Top = work.Bottom - Height - 18;
            }
        }

        private void ClampToScreen()
        {
            double vLeft = SystemParameters.VirtualScreenLeft;
            double vTop = SystemParameters.VirtualScreenTop;
            double vRight = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop + SystemParameters.VirtualScreenHeight;

            if (Left < vLeft) Left = vLeft + 10;
            if (Top < vTop) Top = vTop + 10;
            if (Left + Width > vRight) Left = Math.Max(vLeft + 10, vRight - Width - 10);
            if (Top + Height > vBottom) Top = Math.Max(vTop + 10, vBottom - Height - 10);
        }

        private void SavePosition()
        {
            if (WindowState == WindowState.Normal && !double.IsNaN(Left) && !double.IsNaN(Top))
            {
                _settings.Left = Left;
                _settings.Top = Top;
                _settings.Save();
            }
        }

        private void SetupTrayIcon()
        {
            Drawing.Icon appIcon = Drawing.SystemIcons.Application;
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                var extracted = Drawing.Icon.ExtractAssociatedIcon(exePath);
                if (extracted != null) appIcon = extracted;
            }
            catch { }

            _trayIcon = new Forms.NotifyIcon
            {
                Text = Ui.AppName + " (" + _activePreset.Label + ")",
                Icon = appIcon,
                Visible = true
            };

            var menu = new Forms.ContextMenuStrip();
            _trayToggleItem = new Forms.ToolStripMenuItem(Ui.Text("Panoyu Aç / Kapat (", "Show or hide board (") + _activePreset.Label + ")");
            _trayToggleItem.Click += (s, e) => Dispatcher.Invoke(TogglePanel);
            menu.Items.Add(_trayToggleItem);

            var hkMenu = new Forms.ToolStripMenuItem(Ui.Text("Kısayol Seç", "Choose shortcut"));
            foreach (var preset in _presets)
            {
                var pLocal = preset;
                var mi = new Forms.ToolStripMenuItem(pLocal.Label);
                mi.Click += (s, e) => Dispatcher.Invoke(() =>
                {
                    _activePreset = pLocal;
                    _settings.HotkeyId = pLocal.Id;
                    _settings.Save();
                    RegisterActiveHotkey();
                    ShowToast(Ui.Text("Kısayol: ", "Shortcut: ") + pLocal.Label);
                });
                hkMenu.DropDownItems.Add(mi);
            }
            menu.Items.Add(hkMenu);

            var szMenu = new Forms.ToolStripMenuItem(Ui.Text("Görsel Boyutu", "Thumbnail size"));
            foreach (var sp in _sizePresets)
            {
                var sLocal = sp;
                var mi = new Forms.ToolStripMenuItem(sLocal.Label);
                mi.Click += (s, e) => Dispatcher.Invoke(() =>
                {
                    _activeSize = sLocal;
                    _settings.SizeMode = sLocal.Id;
                    _settings.Save();
                    _sizeText.Text = sLocal.Label;
                    ApplySizeModeToPanel();
                });
                szMenu.DropDownItems.Add(mi);
            }
            menu.Items.Add(szMenu);

            menu.Items.Add(Ui.Text("Klasör Seç...", "Choose folder…"), null, (s, e) => Dispatcher.Invoke(PickFolder));
            menu.Items.Add(Ui.Text("Yenile", "Refresh"), null, (s, e) => Dispatcher.Invoke(RefreshFiles));
            menu.Items.Add(Ui.Text("Varsayılan klasöre dön", "Use default folder"), null,
                (s, e) => Dispatcher.Invoke(() => SetFolder(ScreenshotFolders.DefaultPath())));
            menu.Items.Add(new Forms.ToolStripSeparator());

            var startupItem = new Forms.ToolStripMenuItem(Ui.Text("Windows Başlangıcında Çalıştır", "Start with Windows"))
            {
                Checked = IsStartupEnabled()
            };
            startupItem.Click += (s, e) =>
            {
                bool next = !startupItem.Checked;
                SetStartupEnabled(next);
                startupItem.Checked = IsStartupEnabled();
            };
            menu.Items.Add(startupItem);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(Ui.Text("Çıkış", "Exit"), null, (s, e) => Dispatcher.Invoke(() =>
            {
                _allowClose = true;
                Close();
            }));

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left)
                    Dispatcher.Invoke(TogglePanel);
            };
        }

        private static bool IsStartupEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    return key != null && key.GetValue("ScreenshotBoard") != null;
                }
            }
            catch { return false; }
        }

        public static void SetStartupEnabled(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        string exe = Process.GetCurrentProcess().MainModule.FileName;
                        key.SetValue("ScreenshotBoard", "\"" + exe + "\" --tray");
                    }
                    else
                    {
                        key.DeleteValue("ScreenshotBoard", false);
                    }
                }
            }
            catch { }
        }

        private void SetupWatcher()
        {
            _watchDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
            _watchDebounce.Tick += (s, e) =>
            {
                _watchDebounce.Stop();
                if (IsVisible) RefreshFiles();
                else _trimmedWhileHidden = true;
            };
            RestartWatcher();
        }

        private void RestartWatcher()
        {
            try
            {
                if (_watcher != null)
                {
                    _watcher.EnableRaisingEvents = false;
                    _watcher.Dispose();
                    _watcher = null;
                }
                if (Directory.Exists(_settings.FolderPath))
                {
                    _watcher = new FileSystemWatcher(_settings.FolderPath)
                    {
                        IncludeSubdirectories = false,
                        NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime
                    };
                    FileSystemEventHandler trigger = (s, e) => Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _watchDebounce.Stop();
                        _watchDebounce.Start();
                    }));
                    _watcher.Changed += trigger;
                    _watcher.Created += trigger;
                    _watcher.Deleted += trigger;
                    _watcher.Renamed += (s, e) => trigger(s, e);
                    _watcher.EnableRaisingEvents = true;
                }
            }
            catch { }
        }

        private void PickFolder()
        {
            _suppressAutoHide = true;
            try
            {
                using (var dlg = new Forms.FolderBrowserDialog())
                {
                    dlg.Description = Ui.Text("Ekran görüntülerinin bulunduğu klasörü seç", "Select the folder containing your screenshots");
                    if (Directory.Exists(_settings.FolderPath))
                        dlg.SelectedPath = _settings.FolderPath;
                    if (dlg.ShowDialog() == Forms.DialogResult.OK && Directory.Exists(dlg.SelectedPath))
                    {
                        SetFolder(dlg.SelectedPath);
                    }
                }
            }
            finally
            {
                _suppressAutoHide = false;
            }
        }

        private void SetFolder(string path)
        {
            _settings.FolderPath = path;
            _settings.Save();
            _folderButton.ToolTip = Ui.Text("Klasör seç", "Choose folder") + " (" + ShortenPath(path) + ")";
            RestartWatcher();
            if (IsVisible) RefreshFiles();
            else _trimmedWhileHidden = true;
        }

        private void RefreshFiles()
        {
            int gen = Interlocked.Increment(ref _loadGeneration);
            _loadedCount = 0;
            _allFiles = new List<FileInfo>();
            _isLoadingMore = false;
            _visibleItems.Clear();

            string folder = _settings.FolderPath;
            bool savedOnly = _showSavedOnly;
            var pinnedSnapshot = new HashSet<string>(_settings.PinnedFiles, StringComparer.OrdinalIgnoreCase);

            Task.Run(() =>
            {
                var list = new List<FileInfo>();
                try
                {
                    if (savedOnly)
                    {
                        list = pinnedSnapshot
                            .Where(p => File.Exists(p) && ImageExts.Contains(Path.GetExtension(p)))
                            .Select(p => new FileInfo(p))
                            .OrderByDescending(f => f.LastWriteTimeUtc)
                            .ToList();
                    }
                    else if (Directory.Exists(folder))
                    {
                        var dir = new DirectoryInfo(folder);
                        list = dir.EnumerateFiles()
                            .Where(f => ImageExts.Contains(f.Extension))
                            .OrderByDescending(f => f.LastWriteTimeUtc)
                            .ToList();
                    }
                }
                catch { }

                Dispatcher.Invoke(() =>
                {
                    if (gen != _loadGeneration) return;
                    _allFiles = list;
                    _countBadge.Text = list.Count.ToString();
                    _emptyHint.Text = savedOnly
                        ? Ui.Text("Henüz pinlenmiş görsel yok.\nGörsellerin sağ üstündeki raptiye simgesine tıkla.", "No saved screenshots yet.\nClick the pin in the top-right corner of a screenshot.")
                        : Ui.Text("Bu klasörde ekran görüntüsü bulunamadı.", "No screenshots found in this folder.");
                    if (!savedOnly && !Directory.Exists(folder))
                        _emptyHint.Text = Ui.Text("Ekran görüntüsü klasörü henüz yok. Bir klasör seçebilir veya ilk ekran görüntünü alabilirsin.", "The screenshots folder does not exist yet. Choose a folder or take your first screenshot.");
                    _emptyHint.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                    LoadNextPage(gen);
                });
            });
        }

        private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (_isLoadingMore || _loadedCount >= _allFiles.Count) return;
            if (_scrollViewer.ScrollableHeight > 0 &&
                _scrollViewer.VerticalOffset >= _scrollViewer.ScrollableHeight - 200)
            {
                LoadNextPage(_loadGeneration);
            }
        }

        private void LoadNextPage(int gen)
        {
            if (_isLoadingMore || _loadedCount >= _allFiles.Count) return;
            _isLoadingMore = true;

            int start = _loadedCount;
            int take = Math.Min(PAGE_SIZE, _allFiles.Count - start);
            var batchFiles = _allFiles.Skip(start).Take(take).ToList();
            _loadedCount += take;
            Visibility timeVis = _activeSize.ShowTimeOverlay ? Visibility.Visible : Visibility.Collapsed;
            var pinnedSnapshot = new HashSet<string>(_settings.PinnedFiles, StringComparer.OrdinalIgnoreCase);

            Task.Run(() =>
            {
                var prepared = new List<ScreenshotItem>(batchFiles.Count);
                foreach (var fi in batchFiles)
                {
                    if (gen != _loadGeneration) return;
                    var localTime = fi.LastWriteTime;
                    var item = new ScreenshotItem
                    {
                        FilePath = fi.FullName,
                        FileName = fi.Name,
                        ModifiedUtc = fi.LastWriteTimeUtc,
                        IsPhotoPinned = pinnedSnapshot.Contains(fi.FullName),
                        TimeVisibility = timeVis,
                        TimeLabel = localTime.Date == DateTime.Today
                            ? localTime.ToString("HH:mm")
                            : localTime.ToString("dd.MM HH:mm")
                    };
                    double ratio = ReadImageRatioFast(fi.FullName);
                    item.ClassifyRatio(ratio);
                    prepared.Add(item);
                }

                Dispatcher.Invoke(() =>
                {
                    if (gen != _loadGeneration) return;
                    foreach (var it in prepared)
                        _visibleItems.Add(it);
                    _isLoadingMore = false;
                });

                foreach (var item in prepared)
                {
                    if (gen != _loadGeneration) return;
                    int decodeW = item.IsBanner ? 400 : 260;
                    var bmp = LoadThumbnailReadOnly(item.FilePath, decodeW);
                    if (bmp != null && gen == _loadGeneration)
                    {
                        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                        {
                            if (gen == _loadGeneration)
                                item.Thumbnail = bmp;
                        }));
                    }
                }
            });
        }

        private static double ReadImageRatioFast(string path)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                    if (decoder.Frames.Count > 0)
                    {
                        var frame = decoder.Frames[0];
                        if (frame.PixelHeight > 0)
                            return (double)frame.PixelWidth / (double)frame.PixelHeight;
                    }
                }
            }
            catch { }
            return 1.33;
        }

        private static BitmapSource LoadThumbnailReadOnly(string path, int decodeWidth)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    if (decodeWidth > 0) bmp.DecodePixelWidth = decodeWidth;
                    bmp.StreamSource = fs;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }
            }
            catch { return null; }
        }

        private static bool IsInsidePinButton(DependencyObject source)
        {
            DependencyObject cur = source;
            while (cur != null)
            {
                var fe = cur as FrameworkElement;
                if (fe != null && Equals(fe.Tag, "PhotoPinBtn"))
                    return true;
                cur = VisualTreeHelper.GetParent(cur);
            }
            return false;
        }

        private void OnCardMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (IsInsidePinButton(e.OriginalSource as DependencyObject))
                return;

            var fe = sender as FrameworkElement;
            var item = fe != null ? fe.DataContext as ScreenshotItem : null;
            if (item == null) return;

            var now = DateTime.UtcNow;
            bool isDouble = e.ClickCount >= 2
                || (_lastClickPath == item.FilePath && (now - _lastClickUtc).TotalMilliseconds <= 320);

            if (isDouble)
            {
                _singleClickTimer.Stop();
                _pendingClickItem = null;
                _lastClickPath = null;
                _handledDoubleClick = true;
                _dragCandidate = null;
                _isDraggingItem = false;
                e.Handled = true;
                OpenInDefaultViewer(item.FilePath);
                return;
            }

            _lastClickPath = item.FilePath;
            _lastClickUtc = now;
            _handledDoubleClick = false;
            _dragCandidate = item;
            _dragStartPoint = e.GetPosition(this);
            _isDraggingItem = false;
        }

        private void OnCardMouseMove(object sender, MouseEventArgs e)
        {
            if (IsInsidePinButton(e.OriginalSource as DependencyObject))
                return;
            if (e.LeftButton != MouseButtonState.Pressed || _dragCandidate == null || _isDraggingItem || _handledDoubleClick)
                return;

            Point cur = e.GetPosition(this);
            if (Math.Abs(cur.X - _dragStartPoint.X) > 6 || Math.Abs(cur.Y - _dragStartPoint.Y) > 6)
            {
                _singleClickTimer.Stop();
                _pendingClickItem = null;
                _isDraggingItem = true;
                var item = _dragCandidate;
                if (File.Exists(item.FilePath))
                {
                    var data = new DataObject(DataFormats.FileDrop, new[] { item.FilePath });
                    DragDrop.DoDragDrop((DependencyObject)sender, data, DragDropEffects.Copy);
                }
                _dragCandidate = null;
                _isDraggingItem = false;
                if (!_settings.IsPinned)
                    HidePanel();
            }
        }

        private void OnCardMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (IsInsidePinButton(e.OriginalSource as DependencyObject))
                return;
            if (_handledDoubleClick)
            {
                _handledDoubleClick = false;
                return;
            }
            if (_isDraggingItem) return;

            var fe = sender as FrameworkElement;
            var item = fe != null ? fe.DataContext as ScreenshotItem : null;
            _dragCandidate = null;
            if (item == null || !File.Exists(item.FilePath)) return;

            _pendingClickItem = item;
            _singleClickTimer.Stop();
            _singleClickTimer.Start();
        }

        private void OpenInDefaultViewer(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return;
                Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
                if (!_settings.IsPinned)
                    HidePanel();
                else
                    ShowToast(Ui.Text("Görüntüleyicide açıldı", "Opened in viewer"));
            }
            catch
            {
                ShowToast(Ui.Text("Görsel açılamadı", "Could not open the screenshot"));
            }
        }

        private void CopyImageToClipboard(string filePath)
        {
            try
            {
                var fullBmp = LoadThumbnailReadOnly(filePath, 0);
                if (fullBmp != null)
                {
                    Clipboard.SetImage(fullBmp);
                    if (!_settings.IsPinned)
                        HidePanel();
                    else
                        ShowToast(Ui.Text("Panoya kopyalandı • Ctrl+V", "Copied to clipboard • Ctrl+V"));
                }
            }
            catch
            {
                ShowToast(Ui.Text("Panoya kopyalama başarısız", "Could not copy to clipboard"));
            }
        }

        private void ShowToast(string message)
        {
            _toastText.Text = message;
            _toastBorder.Visibility = Visibility.Visible;
            if (_toastTimer == null)
            {
                _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
                _toastTimer.Tick += (s, e) =>
                {
                    _toastTimer.Stop();
                    _toastBorder.Visibility = Visibility.Collapsed;
                };
            }
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private static string ShortenPath(string p)
        {
            if (string.IsNullOrEmpty(p)) return "";
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (p.StartsWith(home, StringComparison.OrdinalIgnoreCase))
                return "~" + p.Substring(home.Length);
            return p;
        }

        private void OnWindowClosing(object sender, CancelEventArgs e)
        {
            if (!_allowClose)
            {
                e.Cancel = true;
                HidePanel();
                return;
            }

            SavePosition();
            try
            {
                var helper = new WindowInteropHelper(this);
                NativeWin.UnregisterHotKey(helper.Handle, HOTKEY_ID);
            }
            catch { }
            if (_watcher != null) _watcher.Dispose();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
        }
    }

}
