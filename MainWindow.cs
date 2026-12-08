using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using QinjiImuLinux.Controls;
using QinjiImuLinux.Services;

namespace QinjiImuLinux
{
    /// <summary>主窗口：三维安装示意 + 安装参数 + 串口通信（对应 Windows 版 MainForm）。</summary>
    public class MainWindow : Window
    {
        private readonly SerialService _serial = new SerialService();
        private readonly ConfigData _config = new ConfigData();

        private SceneView _scene;
        private InfoBadge _badgeModel;
        private InfoBadge _badgeSerial;
        private InfoBadge _badgeSoftware;

        private NumberBox _headBox;
        private NumberBox _baselineBox;
        private NumberBox _gxBox;
        private NumberBox _gyBox;
        private NumberBox _gzBox;
        private NumberBox _pxBox;
        private NumberBox _pyBox;
        private NumberBox _pzBox;

        private RComboBox _mountCombo;
        private RComboBox _carrierCombo;
        private RComboBox _portCombo;
        private RComboBox _baudCombo;
        private TextInput _cxInput;
        private TextInput _cyInput;
        private TextInput _czInput;

        private RButton _connectButton;
        private RButton _refreshPortsButton;
        private RButton _clearLogButton;

        private TextInput _commandInput;
        private ScrollViewer _logScroll;
        private StackPanel _logStack;
        private TextBlock _serialStatus;
        private TextBlock _configStatus;
        private TextBlock _mountInfoLabel;
        private TextBlock _coordHint;
        private CheckBox _autoReadCheck;
        private CheckBox _timestampCheck;

        private bool _loading;
        private bool _queriesSent;
        private DeviceConfigForm _deviceForm;
        private TraceForm _traceForm;
        private TextBlock _lastLogLine;
        private string _lastLogKey;
        private int _lastRepeatCount;
        private int _logChars;

        public MainWindow()
        {
            Title = "组合导航配置软件 · V1.0.0";
            Background = new SolidColorBrush(AppTheme.Bg);
            FontFamily = AppTheme.FontUI;
            Width = 1420;
            Height = 880;
            MinWidth = 1240;
            MinHeight = 780;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = LoadAppIcon();

            BuildUi();
            WireSerialEvents();
            RefreshPorts();
            PullConfigFromUi();
            _scene.SetConfig(_config);
            UpdateMountInfo();
            UpdateCoordHint();

            _configStatus.Text = "参数修改后三维示意图实时联动";
            AppendLog("SYS", "就绪 · 请选择串口并连接，连接后将自动读取设备信息");

            Closed += (s, e) =>
            {
                try
                {
                    _serial.Dispose();
                }
                catch
                {
                    // ignored
                }
            };
        }

        private static WindowIcon LoadAppIcon()
        {
            try
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                {
                    if (stream != null)
                    {
                        return new WindowIcon(stream);
                    }
                }
            }
            catch
            {
                // ignored
            }

            return null;
        }

        private void BuildUi()
        {
            var root = new Grid
            {
                RowDefinitions = new RowDefinitions("78,*,32"),
                Background = new SolidColorBrush(AppTheme.Bg)
            };

            Control header = BuildHeader();
            Control body = BuildBody();
            Control footer = BuildFooter();

            Grid.SetRow(header, 0);
            Grid.SetRow(body, 1);
            Grid.SetRow(footer, 2);
            root.Children.Add(header);
            root.Children.Add(body);
            root.Children.Add(footer);

            Content = root;
        }

        private Control BuildHeader()
        {
            var header = new Border
            {
                Background = new SolidColorBrush(Colors.White),
                BorderBrush = new SolidColorBrush(AppTheme.Border),
                BorderThickness = new Thickness(0, 0, 0, 1)
            };

            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("330,*,Auto"),
                Margin = new Thickness(0)
            };

            var logo = new LogoMark
            {
                Width = 46,
                Height = 46,
                Margin = new Thickness(20, 16, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };

            var title = new TextBlock
            {
                Text = "组合导航配置软件",
                FontSize = AppTheme.FontTitle,
                FontFamily = AppTheme.FontUI,
                FontWeight = FontWeight.Bold,
                Foreground = new SolidColorBrush(AppTheme.Text),
                Margin = new Thickness(78, 12, 0, 0)
            };

            var subtitle = new TextBlock
            {
                Text = "武汉秦冀智能 · 组合导航安装参数配置与串口调试",
                FontSize = AppTheme.FontLogoSub,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextSecondary),
                Margin = new Thickness(80, 44, 0, 0)
            };

            var left = new Panel();
            left.Children.Add(logo);
            left.Children.Add(title);
            left.Children.Add(subtitle);
            Grid.SetColumn(left, 0);
            grid.Children.Add(left);

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 14,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 23, 0, 0)
            };

            var deviceConfig = new RButton
            {
                Text = "惯导配置",
                Kind = RButtonKind.Secondary,
                Width = 126,
                Height = 32
            };
            deviceConfig.Click += (s, e) => OpenDeviceConfig();

            var traceButton = new RButton
            {
                Text = "轨迹显示",
                Kind = RButtonKind.Secondary,
                Width = 140,
                Height = 32
            };
            traceButton.Click += (s, e) => OpenTrace();

            buttons.Children.Add(deviceConfig);
            buttons.Children.Add(traceButton);
            Grid.SetColumn(buttons, 1);
            grid.Children.Add(buttons);

            var badges = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 15, 16, 0)
            };

            _badgeModel = new InfoBadge { Caption = "设备型号", AccentColor = AppTheme.Blue };
            _badgeSerial = new InfoBadge { Caption = "设备序列号", AccentColor = AppTheme.Cyan };
            _badgeSoftware = new InfoBadge { Caption = "软件版本", AccentColor = AppTheme.Accent };

            badges.Children.Add(_badgeSoftware);
            badges.Children.Add(_badgeSerial);
            badges.Children.Add(_badgeModel);
            Grid.SetColumn(badges, 2);
            grid.Children.Add(badges);

            header.Child = grid;
            return header;
        }

        private Control BuildBody()
        {
            var body = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,420,376"),
                Margin = new Thickness(14, 12, 14, 10),
                Background = new SolidColorBrush(AppTheme.Bg)
            };

            Control scene = BuildSceneCard();
            Control config = BuildConfigCard();
            Control serial = BuildSerialCard();

            Grid.SetColumn(scene, 0);
            Grid.SetColumn(config, 1);
            Grid.SetColumn(serial, 2);
            scene.Margin = new Thickness(0, 0, 14, 0);
            config.Margin = new Thickness(0, 0, 14, 0);
            body.Children.Add(scene);
            body.Children.Add(config);
            body.Children.Add(serial);
            return body;
        }

        private Control BuildSceneCard()
        {
            var card = new CardPanel { Title = "三维安装示意" };

            var carrierBox = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Top
            };

            var carrierCaption = new TextBlock
            {
                Text = "载体",
                FontSize = AppTheme.FontSmall,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 0)
            };

            _carrierCombo = new RComboBox { Width = 112, Height = 30 };
            _carrierCombo.AddRange("车辆", "船");
            _carrierCombo.SelectedIndex = 0;
            _carrierCombo.SelectedIndexChanged += (s, e) => CarrierComboOnSelectedIndexChanged();

            carrierBox.Children.Add(carrierCaption);
            carrierBox.Children.Add(_carrierCombo);
            card.HeaderRight = carrierBox;

            _scene = new SceneView();
            card.Content.Children.Add(_scene);
            return card;
        }

        private Control BuildConfigCard()
        {
            var card = new CardPanel { Title = "安装参数", Subtitle = "修改后写入惯导" };

            var stack = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 4) };

            Control head = BuildHeadOffsetSection();
            Control gnss = BuildLeverSection(true);
            Control point = BuildLeverSection(false);
            Control coordinate = BuildCoordinateSection();
            Control actions = BuildActions();
            Control status = BuildConfigStatus();

            head.Height = 138;
            gnss.Height = 96;
            point.Height = 96;
            coordinate.Height = 138;
            actions.Height = 42;
            status.Height = 22;

            stack.Children.Add(head);
            stack.Children.Add(gnss);
            stack.Children.Add(point);
            stack.Children.Add(coordinate);
            stack.Children.Add(actions);
            stack.Children.Add(status);

            var scroll = new ScrollViewer
            {
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                Content = stack
            };
            card.Content.Children.Add(scroll);
            return card;
        }

        private Control BuildHeadOffsetSection()
        {
            var section = new SectionPanel { Title = "1 · 定向基线与载体坐标系夹角" };

            var grid = new Grid
            {
                RowDefinitions = new RowDefinitions("18,34,18,34,16"),
                ColumnDefinitions = new ColumnDefinitions("*,126")
            };

            var mountCaption = Caption("安装方式", 0, 0);
            var valueCaption = Caption("夹角值", 0, 0);
            valueCaption.TextAlignment = TextAlignment.Right;
            Grid.SetColumn(valueCaption, 1);
            grid.Children.Add(mountCaption);
            grid.Children.Add(valueCaption);

            _mountCombo = new RComboBox { Height = 30, HorizontalAlignment = HorizontalAlignment.Stretch };
            _mountCombo.AddRange(
                "自定义 / 手动填写",
                "定位右 / 定向左  →  270°",
                "定位前 / 定向后  →  180°",
                "定位左 / 定向右  →  90°",
                "定位后 / 定向前  →  0°");
            _mountCombo.SelectedIndex = 0;
            _mountCombo.SelectedIndexChanged += (s, e) => MountComboOnSelectedIndexChanged();
            Grid.SetRow(_mountCombo, 1);
            Grid.SetColumn(_mountCombo, 0);
            _mountCombo.Margin = new Thickness(0, 0, 8, 0);
            grid.Children.Add(_mountCombo);

            _headBox = new NumberBox
            {
                Height = 30,
                Decimals = 1,
                MinValue = 0,
                MaxValue = 359.9,
                Unit = "°",
                VerticalAlignment = VerticalAlignment.Center
            };
            _headBox.ValueChanged += (s, e) => ConfigValueOnChanged();
            _headBox.SetValueSilently(0);
            Grid.SetRow(_headBox, 1);
            Grid.SetColumn(_headBox, 1);
            grid.Children.Add(_headBox);

            _mountInfoLabel = new TextBlock
            {
                Text = "判定：前后安装 · 定向天线在前方",
                FontSize = AppTheme.FontTiny,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(_mountInfoLabel, 2);
            Grid.SetColumnSpan(_mountInfoLabel, 2);
            grid.Children.Add(_mountInfoLabel);

            var baselineCaption = Caption("定向基线长度", 0, 3);
            Grid.SetRow(baselineCaption, 3);
            Grid.SetColumnSpan(baselineCaption, 2);
            baselineCaption.VerticalAlignment = VerticalAlignment.Top;
            baselineCaption.Margin = new Thickness(0, 2, 0, 0);
            grid.Children.Add(baselineCaption);

            var tip = new TextBlock
            {
                Text = "仅用于三维示意图，不下发设备",
                FontSize = AppTheme.FontTiny,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextMuted),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0)
            };
            Grid.SetRow(tip, 4);
            grid.Children.Add(tip);

            _baselineBox = new NumberBox
            {
                Height = 34,
                Decimals = 2,
                MinValue = 0,
                MaxValue = 20,
                Unit = "m"
            };
            _baselineBox.ValueChanged += (s, e) => ConfigValueOnChanged();
            _baselineBox.SetValueSilently(0);
            Grid.SetRow(_baselineBox, 3);
            Grid.SetColumn(_baselineBox, 1);
            Grid.SetRowSpan(_baselineBox, 2);
            grid.Children.Add(_baselineBox);

            section.Body.Children.Add(grid);
            return section;
        }

        private Control BuildLeverSection(bool gnss)
        {
            var section = new SectionPanel
            {
                Title = gnss ? "2 · 定位天线相对于惯导的位置" : "3 · 目标点相对于惯导的位置"
            };

            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*") };

            var fx = new Field("X 左负右正", "m", 3, -50, 50);
            var fy = new Field("Y 后负前正", "m", 3, -50, 50);
            var fz = new Field("Z 下负上正", "m", 3, -50, 50);
            fx.Margin = new Thickness(0, 0, 6, 0);
            fy.Margin = new Thickness(0, 0, 6, 0);
            fz.Margin = new Thickness(0);

            if (gnss)
            {
                _gxBox = fx.Box;
                _gyBox = fy.Box;
                _gzBox = fz.Box;
            }
            else
            {
                _pxBox = fx.Box;
                _pyBox = fy.Box;
                _pzBox = fz.Box;
            }

            fx.Box.ValueChanged += (s, e) => ConfigValueOnChanged();
            fy.Box.ValueChanged += (s, e) => ConfigValueOnChanged();
            fz.Box.ValueChanged += (s, e) => ConfigValueOnChanged();

            Grid.SetColumn(fx, 0);
            Grid.SetColumn(fy, 1);
            Grid.SetColumn(fz, 2);
            row.Children.Add(fx);
            row.Children.Add(fy);
            row.Children.Add(fz);

            section.Body.Children.Add(row);
            return section;
        }

        private Control BuildCoordinateSection()
        {
            var section = new SectionPanel { Title = "4 · 惯导与载体坐标系夹角（填 x / y / z）" };

            var grid = new Grid
            {
                RowDefinitions = new RowDefinitions("58,18,16"),
                ColumnDefinitions = new ColumnDefinitions("*,*,*")
            };

            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*") };

            var fx = MakeTokenField("X 轴", "x", out _cxInput);
            var fy = MakeTokenField("Y 轴", "y", out _cyInput);
            var fz = MakeTokenField("Z 轴", "z", out _czInput);
            fx.Margin = new Thickness(0, 0, 6, 0);
            fy.Margin = new Thickness(0, 0, 6, 0);
            fz.Margin = new Thickness(0);

            _cxInput.Value = "x";
            _cyInput.Value = "y";
            _czInput.Value = "z";

            _cxInput.ValueChanged += (s, e) => ConfigValueOnChanged();
            _cyInput.ValueChanged += (s, e) => ConfigValueOnChanged();
            _czInput.ValueChanged += (s, e) => ConfigValueOnChanged();

            Grid.SetColumn(fx, 0);
            Grid.SetColumn(fy, 1);
            Grid.SetColumn(fz, 2);
            row.Children.Add(fx);
            row.Children.Add(fy);
            row.Children.Add(fz);
            grid.Children.Add(row);

            _coordHint = new TextBlock
            {
                Text = string.Empty,
                FontSize = AppTheme.FontSmall,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.Accent),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(_coordHint, 1);
            Grid.SetColumnSpan(_coordHint, 3);
            grid.Children.Add(_coordHint);

            var coordTip = new TextBlock
            {
                Text = "只能填 x / y / z（可带负号），例如 -y,x,z",
                FontSize = AppTheme.FontTiny,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextMuted),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(coordTip, 2);
            Grid.SetColumnSpan(coordTip, 3);
            grid.Children.Add(coordTip);

            section.Body.Children.Add(grid);
            return section;
        }

        private static Control MakeTokenField(string caption, string placeholder, out TextInput input)
        {
            var panel = new Grid
            {
                RowDefinitions = new RowDefinitions("18,34"),
                Background = new SolidColorBrush(Colors.Transparent)
            };

            var label = new TextBlock
            {
                Text = caption,
                FontSize = AppTheme.FontSmall,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 0, 0)
            };
            Grid.SetRow(label, 0);
            panel.Children.Add(label);

            var box = new TextInput { Height = 34, Placeholder = placeholder };
            Grid.SetRow(box, 1);
            panel.Children.Add(box);
            input = box;
            return panel;
        }

        private Control BuildActions()
        {
            var row = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("24*,31*,24*,21*"),
                Margin = new Thickness(0, 2, 0, 6)
            };

            var read = new RButton { Text = "读取设备", Kind = RButtonKind.Secondary, Height = 34 };
            var write = new RButton { Text = "写入设备", Kind = RButtonKind.Primary, Height = 34 };
            var export = new RButton { Text = "导出指令", Kind = RButtonKind.Secondary, Height = 34 };
            var reset = new RButton { Text = "恢复默认", Kind = RButtonKind.Ghost, Height = 34 };

            read.Click += (s, e) => ReadFromDevice();
            write.Click += async (s, e) => await WriteToDeviceAsync();
            export.Click += async (s, e) => await ExportCommandsAsync();
            reset.Click += (s, e) => ResetDefaults();

            read.Margin = new Thickness(0, 0, 6, 0);
            write.Margin = new Thickness(0, 0, 6, 0);
            export.Margin = new Thickness(0, 0, 6, 0);

            Grid.SetColumn(read, 0);
            Grid.SetColumn(write, 1);
            Grid.SetColumn(export, 2);
            Grid.SetColumn(reset, 3);
            row.Children.Add(read);
            row.Children.Add(write);
            row.Children.Add(export);
            row.Children.Add(reset);
            return row;
        }

        private Control BuildConfigStatus()
        {
            var panel = new Panel();
            _configStatus = new TextBlock
            {
                Text = "参数修改后实时联动三维示意图",
                FontSize = AppTheme.FontSmall,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextMuted),
                VerticalAlignment = VerticalAlignment.Center
            };
            panel.Children.Add(_configStatus);
            return panel;
        }

        private Control BuildSerialCard()
        {
            var card = new CardPanel { Title = "串口通信", Subtitle = "连接后自动识别设备" };

            var layout = new Grid
            {
                RowDefinitions = new RowDefinitions("124,28,*,46"),
                Background = new SolidColorBrush(Colors.White)
            };

            Control top = BuildSerialTop();
            Control toolbar = BuildLogToolbar();
            Control log = BuildLogBox();
            Control command = BuildCommandRow();

            Grid.SetRow(top, 0);
            Grid.SetRow(toolbar, 1);
            Grid.SetRow(log, 2);
            Grid.SetRow(command, 3);
            layout.Children.Add(top);
            layout.Children.Add(toolbar);
            layout.Children.Add(log);
            layout.Children.Add(command);

            card.Content.Children.Add(layout);
            return card;
        }

        private Control BuildSerialTop()
        {
            var grid = new Grid
            {
                RowDefinitions = new RowDefinitions("18,32,38,22"),
                ColumnDefinitions = new ColumnDefinitions("196,*"),
                Margin = new Thickness(2, 0, 0, 0)
            };

            var portCaption = Caption("串口", 0, 0);
            portCaption.VerticalAlignment = VerticalAlignment.Bottom;
            Grid.SetRow(portCaption, 0);
            Grid.SetColumn(portCaption, 0);
            grid.Children.Add(portCaption);

            var baudCaption = Caption("波特率", 0, 0);
            baudCaption.VerticalAlignment = VerticalAlignment.Bottom;
            Grid.SetRow(baudCaption, 0);
            Grid.SetColumn(baudCaption, 1);
            grid.Children.Add(baudCaption);

            var portRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Top
            };

            _portCombo = new RComboBox { Width = 146, Height = 30 };
            _refreshPortsButton = new RButton
            {
                Text = "刷新",
                Kind = RButtonKind.Subtle,
                Width = 44,
                Height = 30
            };
            _refreshPortsButton.Click += (s, e) => RefreshPorts();

            portRow.Children.Add(_portCombo);
            portRow.Children.Add(_refreshPortsButton);
            Grid.SetRow(portRow, 1);
            Grid.SetColumn(portRow, 0);
            grid.Children.Add(portRow);

            _baudCombo = new RComboBox
            {
                Width = 122,
                Height = 30,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };
            _baudCombo.AddRange("9600", "38400", "57600", "115200", "230400", "460800", "921600");
            _baudCombo.SelectedItem = "115200";
            Grid.SetRow(_baudCombo, 1);
            Grid.SetColumn(_baudCombo, 1);
            grid.Children.Add(_baudCombo);

            var connectRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10,
                Margin = new Thickness(0, 4, 0, 0),
                VerticalAlignment = VerticalAlignment.Top
            };

            _connectButton = new RButton
            {
                Text = "连接串口",
                Kind = RButtonKind.Primary,
                Width = 146,
                Height = 34
            };
            _connectButton.Click += async (s, e) => await ToggleConnectionAsync();

            _autoReadCheck = new CheckBox
            {
                Content = "连接后自动读取设备信息",
                FontSize = AppTheme.FontSmall,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextSecondary),
                IsChecked = true,
                VerticalAlignment = VerticalAlignment.Center
            };

            connectRow.Children.Add(_connectButton);
            connectRow.Children.Add(_autoReadCheck);
            Grid.SetRow(connectRow, 2);
            Grid.SetColumnSpan(connectRow, 2);
            grid.Children.Add(connectRow);

            _serialStatus = new TextBlock
            {
                Text = "● 未连接",
                FontSize = AppTheme.FontSmall,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextMuted),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(_serialStatus, 3);
            Grid.SetColumnSpan(_serialStatus, 2);
            grid.Children.Add(_serialStatus);

            return grid;
        }

        private Control BuildLogToolbar()
        {
            var panel = new Panel();

            var caption = new TextBlock
            {
                Text = "通信日志",
                FontSize = AppTheme.FontBody,
                FontFamily = AppTheme.FontUI,
                FontWeight = FontWeight.Bold,
                Foreground = new SolidColorBrush(AppTheme.Text),
                Margin = new Thickness(2, 3, 0, 0)
            };
            panel.Children.Add(caption);

            var right = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 1, 2, 0)
            };

            _timestampCheck = new CheckBox
            {
                Content = "时间戳",
                FontSize = AppTheme.FontTiny,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextSecondary),
                IsChecked = true,
                VerticalAlignment = VerticalAlignment.Center
            };

            _clearLogButton = new RButton
            {
                Text = "清空",
                Kind = RButtonKind.Ghost,
                Width = 48,
                Height = 24
            };
            _clearLogButton.Click += (s, e) => ClearLog();

            right.Children.Add(_timestampCheck);
            right.Children.Add(_clearLogButton);
            panel.Children.Add(right);
            return panel;
        }

        private Control BuildLogBox()
        {
            _logStack = new StackPanel { Spacing = 1 };
            _logScroll = new ScrollViewer
            {
                Background = new SolidColorBrush(AppTheme.LogBg),
                Padding = new Thickness(8, 6, 4, 6),
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                Content = _logStack
            };
            return _logScroll;
        }

        private Control BuildCommandRow()
        {
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,64"),
                Margin = new Thickness(2, 6, 2, 4)
            };

            _commandInput = new TextInput
            {
                Placeholder = "$cmd,get,headoffset*ff",
                Height = 32
            };
            _commandInput.OnEnterKey += (s, e) => SendCustomCommand();

            var send = new RButton
            {
                Text = "发送",
                Kind = RButtonKind.Subtle,
                Height = 32,
                Margin = new Thickness(6, 0, 0, 0)
            };
            send.Click += (s, e) => SendCustomCommand();

            Grid.SetColumn(_commandInput, 0);
            Grid.SetColumn(send, 1);
            grid.Children.Add(_commandInput);
            grid.Children.Add(send);
            return grid;
        }

        private Control BuildFooter()
        {
            var footer = new Border
            {
                Background = new SolidColorBrush(Colors.White),
                BorderBrush = new SolidColorBrush(AppTheme.Border),
                BorderThickness = new Thickness(0, 1, 0, 0)
            };

            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"),
                Margin = new Thickness(18, 0, 18, 0)
            };

            var company = new TextBlock
            {
                Text = "武汉秦冀智能科技有限公司",
                FontSize = AppTheme.FontTiny,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center
            };

            var meta = new TextBlock
            {
                Text = "制作：武汉秦冀智能 · 组合导航配置软件 V1.0.0",
                FontSize = AppTheme.FontTiny,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextMuted),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 18, 0)
            };

            var about = new RButton
            {
                Text = "关于软件",
                Kind = RButtonKind.Ghost,
                Width = 72,
                Height = 24,
                VerticalAlignment = VerticalAlignment.Center
            };
            about.Click += async (s, e) => await ShowNoticeAsync("关于软件",
                "组合导航配置软件  V1.0.0\n\n公司：武汉秦冀智能\n制作：武汉秦冀智能\n\n支持指令：\n$cmd,set,headoffset,x*ff\n$cmd,set,leverarm,gnss,x,y,z*ff\n$cmd,set,leverarm,point,x,y,z*ff\n$cmd,set,coordinate,x,y,z*ff");

            Grid.SetColumn(company, 0);
            Grid.SetColumn(meta, 2);
            Grid.SetColumn(about, 3);
            grid.Children.Add(company);
            grid.Children.Add(meta);
            grid.Children.Add(about);
            footer.Child = grid;
            return footer;
        }

        private static TextBlock Caption(string text, double x, double y)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = AppTheme.FontSmall,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.TextSecondary),
                Margin = new Thickness(x, y, 0, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
        }

        private void OpenDeviceConfig()
        {
            if (_deviceForm != null)
            {
                if (_deviceForm.WindowState == WindowState.Minimized)
                {
                    _deviceForm.WindowState = WindowState.Normal;
                }

                _deviceForm.Activate();
                return;
            }

            _deviceForm = new DeviceConfigForm(_serial);
            _deviceForm.Closed += (s, e) => _deviceForm = null;
            _deviceForm.Show(this);
        }

        private void OpenTrace()
        {
            if (_traceForm != null)
            {
                if (_traceForm.WindowState == WindowState.Minimized)
                {
                    _traceForm.WindowState = WindowState.Normal;
                }

                _traceForm.Activate();
                return;
            }

            _traceForm = new TraceForm(_serial);
            _traceForm.Closed += (s, e) => _traceForm = null;
            _traceForm.Show(this);
        }

        private void WireSerialEvents()
        {
            _serial.Log += (kind, message) => AppendLog(kind, message);
            _serial.StateChanged += (open, port) => Ui(() => UpdateConnectionUi(open, port));
            _serial.DeviceInfoUpdated += info => Ui(() => UpdateDeviceInfo(info));
            _serial.SysInfoCompleted += () => Ui(OnSysInfoCompleted);
            _serial.HeadOffsetReceived += value => Ui(() => OnHeadOffsetReceived(value));
            _serial.LeverArmReceived += (point, x, y, z) => Ui(() => OnLeverArmReceived(point, x, y, z));
            _serial.CoordinateReceived += (x, y, z) => Ui(() => OnCoordinateReceived(x, y, z));
        }

        private void Ui(Action action)
        {
            Dispatcher.UIThread.Post(() =>
            {
                try
                {
                    action();
                }
                catch
                {
                    // 窗口关闭后忽略
                }
            });
        }

        private void AppendLog(string kind, string message)
        {
            Dispatcher.UIThread.Post(() => AppendLogCore(kind, message));
        }

        private void AppendLogCore(string kind, string message)
        {
            if (_logStack == null)
            {
                return;
            }

            Color color;
            string prefix;
            switch (kind)
            {
                case "TX":
                    color = Color.FromArgb(255, 255, 173, 94);
                    prefix = "→ ";
                    break;
                case "RX":
                    color = Color.FromArgb(255, 122, 226, 168);
                    prefix = "← ";
                    break;
                case "ERR":
                    color = Color.FromArgb(255, 255, 118, 122);
                    prefix = "! ";
                    break;
                default:
                    color = Color.FromArgb(255, 134, 156, 184);
                    prefix = "· ";
                    break;
            }

            if (_logChars > 150000)
            {
                ClearLogCore();
            }

            // 连续重复的错误只在同一行累加次数，避免刷屏
            string key = kind == "ERR" ? kind + "|" + message : null;
            if (key != null && key == _lastLogKey && _lastLogLine != null)
            {
                _lastRepeatCount++;
                if (_lastLogLine.Inlines != null)
                {
                    while (_lastLogLine.Inlines.Count > 0)
                    {
                        _lastLogLine.Inlines.RemoveAt(_lastLogLine.Inlines.Count - 1);
                    }

                    _lastLogLine.Inlines.Add(new Run
                    {
                        Text = prefix + message + "  ×" + (_lastRepeatCount + 1),
                        Foreground = new SolidColorBrush(color)
                    });
                }

                _logScroll.ScrollToEnd();
                return;
            }

            _lastLogKey = key;
            _lastRepeatCount = 0;

            var line = new TextBlock
            {
                FontSize = AppTheme.FontMono,
                FontFamily = AppTheme.FontMonoFamily,
                TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 200, 213, 231))
            };

            var inlines = new InlineCollection();
            bool stamp = _timestampCheck == null || _timestampCheck.IsChecked == true;
            if (stamp)
            {
                inlines.Add(new Run
                {
                    Text = "[" + DateTime.Now.ToString("HH:mm:ss.fff") + "] ",
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 92, 112, 138))
                });
            }

            inlines.Add(new Run
            {
                Text = prefix + message,
                Foreground = new SolidColorBrush(color)
            });
            line.Inlines = inlines;

            _logStack.Children.Add(line);
            _lastLogLine = line;
            _logChars += message.Length + 16;

            _logScroll.ScrollToEnd();
        }

        private void ClearLog()
        {
            ClearLogCore();
            AppendLog("SYS", "日志已清空");
        }

        private void ClearLogCore()
        {
            _logStack?.Children.Clear();
            _lastLogLine = null;
            _lastLogKey = null;
            _lastRepeatCount = 0;
            _logChars = 0;
        }

        private void RefreshPorts()
        {
            string current = _portCombo.SelectedText;
            string[] ports = SerialService.GetPortNames();

            while (_portCombo.Count > 0)
            {
                _portCombo.Clear();
            }

            _portCombo.AddRange(ports);

            if (ports.Length == 0)
            {
                SetSerialStatus("● 未发现可用串口", AppTheme.TextMuted);
                return;
            }

            int index = Array.FindIndex(ports, p => string.Equals(p, current, StringComparison.OrdinalIgnoreCase));
            _portCombo.SelectedIndex = index >= 0 ? index : 0;

            if (!_serial.IsOpen)
            {
                SetSerialStatus("● 未连接 · 发现 " + ports.Length + " 个串口", AppTheme.TextMuted);
            }
        }

        private async Task ToggleConnectionAsync()
        {
            if (_serial.IsOpen)
            {
                _serial.Close();
                return;
            }

            string port = _portCombo.SelectedText;
            if (string.IsNullOrWhiteSpace(port))
            {
                SetSerialStatus("● 请选择串口后连接", AppTheme.Danger);
                return;
            }

            int baud = 115200;
            int.TryParse(_baudCombo.SelectedText, out baud);

            _connectButton.IsEnabled = false;
            try
            {
                string error = await Task.Run(() =>
                {
                    _serial.Open(port, baud, out string message);
                    return message;
                });
                if (!string.IsNullOrEmpty(error))
                {
                    SetSerialStatus("● 连接失败：" + error, AppTheme.Danger);
                    await ShowNoticeAsync("串口连接失败", "无法打开串口 " + port + "\n" + error);
                    return;
                }
            }
            finally
            {
                _connectButton.IsEnabled = true;
            }

            _queriesSent = false;
            _configStatus.Text = "已连接，正在获取设备系统信息…";

            if (_autoReadCheck.IsChecked == true)
            {
                _serial.Send(Protocol.SysInfoQuery);
                await Task.Delay(2600);
                if (_serial.IsOpen && !_queriesSent)
                {
                    QueryAllParameters();
                }
            }
        }

        private void UpdateConnectionUi(bool open, string port)
        {
            if (open)
            {
                _connectButton.Text = "断开连接";
                _connectButton.Kind = RButtonKind.Danger;
                _portCombo.IsEnabled = false;
                _baudCombo.IsEnabled = false;
                _refreshPortsButton.IsEnabled = false;
                SetSerialStatus("● 已连接 " + port + " @ " + _baudCombo.SelectedText, AppTheme.Green);
                Title = "组合导航配置软件 · V1.0.0 · " + port;
            }
            else
            {
                _connectButton.Text = "连接串口";
                _connectButton.Kind = RButtonKind.Primary;
                _portCombo.IsEnabled = true;
                _baudCombo.IsEnabled = true;
                _refreshPortsButton.IsEnabled = true;
                _queriesSent = false;
                SetSerialStatus("● 未连接", AppTheme.TextMuted);
                Title = "组合导航配置软件 · V1.0.0";
            }

            _connectButton.InvalidateVisual();
        }

        private void SetSerialStatus(string text, Color color)
        {
            _serialStatus.Text = text;
            _serialStatus.Foreground = new SolidColorBrush(color);
        }

        private void UpdateDeviceInfo(DeviceInfo info)
        {
            _badgeModel.Value = info.Model;
            _badgeSerial.Value = info.Serial;
            _badgeSoftware.Value = info.Software;
            _scene.SetImuModel(info.Model);
        }

        private void OnSysInfoCompleted()
        {
            if (!_serial.IsOpen)
            {
                return;
            }

            _configStatus.Text = "系统信息读取完成，正在读取安装参数…";
            QueryAllParameters();
        }

        private async void QueryAllParameters()
        {
            if (!_serial.IsOpen || _queriesSent)
            {
                return;
            }

            _queriesSent = true;
            _serial.Send(Protocol.HeadOffsetQuery);
            await Task.Delay(220);
            _serial.Send(Protocol.LeverArmQuery);
            await Task.Delay(220);
            _serial.Send(Protocol.CoordinateQuery);
            _configStatus.Text = "已发送参数查询指令";
        }

        private void ReadFromDevice()
        {
            if (!_serial.IsOpen)
            {
                _configStatus.Text = "请先连接串口再读取设备参数";
                return;
            }

            _queriesSent = false;
            QueryAllParameters();
        }

        private async Task WriteToDeviceAsync()
        {
            PullConfigFromUi();
            _scene.SetConfig(_config);

            if (!_serial.IsOpen)
            {
                _configStatus.Text = "未连接串口 · 已更新三维预览，连接后可写入设备";
                return;
            }

            string[] commands = Protocol.BuildAllSetCommands(_config);
            if (!Protocol.IsValidCoordinateToken(_config.CoordX) ||
                !Protocol.IsValidCoordinateToken(_config.CoordY) ||
                !Protocol.IsValidCoordinateToken(_config.CoordZ))
            {
                _configStatus.Text = "第 4 区格式不对：只能填 x / y / z（可带负号），未写入设备";
                await ShowNoticeAsync("参数格式错误",
                    "惯导与载体坐标系夹角只能填 x / y / z（可带负号，例如 -y,x,z）。\n请修正后再写入。");
                return;
            }

            foreach (string command in commands)
            {
                _serial.Send(command);
                await Task.Delay(130);
            }

            _configStatus.Text = "配置指令已发送（" + commands.Length + " 条）· 已发送保存指令";
        }

        private async Task ExportCommandsAsync()
        {
            PullConfigFromUi();
            _scene.SetConfig(_config);

            if (!Protocol.IsValidCoordinateToken(_config.CoordX) ||
                !Protocol.IsValidCoordinateToken(_config.CoordY) ||
                !Protocol.IsValidCoordinateToken(_config.CoordZ))
            {
                _configStatus.Text = "第 4 区格式不对：只能填 x / y / z（可带负号），未导出";
                await ShowNoticeAsync("参数格式错误",
                    "惯导与载体坐标系夹角只能填 x / y / z（可带负号，例如 -y,x,z）。\n请修正后再导出。");
                return;
            }

            string[] commands = Protocol.BuildAllSetCommands(_config);
            string text = BuildCommandText(commands);

            IStorageProvider storage = TopLevel.GetTopLevel(this)?.StorageProvider;
            if (storage == null || !storage.CanSave)
            {
                _configStatus.Text = "当前系统不支持文件保存对话框";
                return;
            }

            IStorageFile file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "导出配置指令",
                SuggestedFileName = "组合导航配置指令_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt",
                DefaultExtension = "txt",
                ShowOverwritePrompt = true,
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("文本文件 (*.txt)") { Patterns = new[] { "*.txt" } },
                    new FilePickerFileType("所有文件 (*.*)") { Patterns = new[] { "*" } }
                }
            });

            if (file == null)
            {
                return;
            }

            try
            {
                await using (Stream stream = await file.OpenWriteAsync())
                await using (var writer = new StreamWriter(stream, new UTF8Encoding(true)))
                {
                    await writer.WriteAsync(text);
                }
            }
            catch (Exception ex)
            {
                _configStatus.Text = "导出失败：" + ex.Message;
                await ShowNoticeAsync("导出失败", "写入文件失败：\n" + ex.Message);
                return;
            }

            _configStatus.Text = "指令已导出（" + commands.Length + " 条）· " + file.Name;
            AppendLog("SYS", "配置指令已导出：" + file.Path.LocalPath);
        }

        private string BuildCommandText(string[] commands)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# 组合导航配置软件 · 配置指令导出");
            sb.AppendLine("# 导出时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("# 载体：" + (_carrierCombo.SelectedIndex == 1 ? "船" : "车辆"));
            sb.AppendLine("#");
            sb.AppendLine("# ---- 参数摘要 ----");
            sb.AppendLine("# 定向基线夹角 headoffset：" + AppTheme.Fmt(_config.HeadOffset) + " °（" +
                          MountInfo.Describe(_config.HeadOffset) + "）");
            sb.AppendLine("# 定位天线相对于惯导的位置 leverarm gnss：" + AppTheme.Fmt(_config.GnssX) + ", " +
                          AppTheme.Fmt(_config.GnssY) + ", " + AppTheme.Fmt(_config.GnssZ) + " m");
            sb.AppendLine("# 目标点相对于惯导的位置 leverarm point：" + AppTheme.Fmt(_config.PointX) + ", " +
                          AppTheme.Fmt(_config.PointY) + ", " + AppTheme.Fmt(_config.PointZ) + " m");
            sb.AppendLine("# 惯导与载体坐标系夹角 coordinate：" + Protocol.NormalizeToken(_config.CoordX) + ", " +
                          Protocol.NormalizeToken(_config.CoordY) + ", " + Protocol.NormalizeToken(_config.CoordZ));
            sb.AppendLine("# 定向基线长度（仅用于三维示意，不下发）：" + AppTheme.Fmt(_config.Baseline) + " m");
            sb.AppendLine("# ---- 指令 ----");
            foreach (string command in commands)
            {
                sb.AppendLine(command);
            }

            return sb.ToString();
        }

        private void OnHeadOffsetReceived(double value)
        {
            _headBox.SetValueSilently(value);
            PullConfigFromUi();
            _scene.SetConfig(_config);
            UpdateMountInfo();
            _configStatus.Text = "已读取定向基线夹角：" + AppTheme.Fmt(value) + "°";
        }

        private void OnLeverArmReceived(bool point, double x, double y, double z)
        {
            if (point)
            {
                _pxBox.SetValueSilently(x);
                _pyBox.SetValueSilently(y);
                _pzBox.SetValueSilently(z);
                _configStatus.Text = "已读取目标点杆臂：" + AppTheme.Fmt(x) + ", " + AppTheme.Fmt(y) + ", " + AppTheme.Fmt(z);
            }
            else
            {
                _gxBox.SetValueSilently(x);
                _gyBox.SetValueSilently(y);
                _gzBox.SetValueSilently(z);
                _configStatus.Text = "已读取惯导杆臂：" + AppTheme.Fmt(x) + ", " + AppTheme.Fmt(y) + ", " + AppTheme.Fmt(z);
            }

            PullConfigFromUi();
            _scene.SetConfig(_config);
        }

        private void OnCoordinateReceived(string x, string y, string z)
        {
            _loading = true;
            try
            {
                _cxInput.Value = Protocol.NormalizeToken(x);
                _cyInput.Value = Protocol.NormalizeToken(y);
                _czInput.Value = Protocol.NormalizeToken(z);
            }
            finally
            {
                _loading = false;
            }

            PullConfigFromUi();
            _scene.SetConfig(_config);
            UpdateCoordHint();
            _configStatus.Text = "已读取载体坐标系夹角：" + _cxInput.Value + ", " + _cyInput.Value + ", " + _czInput.Value;
        }

        private void UpdateCoordHint()
        {
            if (_coordHint == null || _cxInput == null)
            {
                return;
            }

            string x = _cxInput.Value;
            string y = _cyInput.Value;
            string z = _czInput.Value;
            if (!Protocol.IsValidCoordinateToken(x) || !Protocol.IsValidCoordinateToken(y) ||
                !Protocol.IsValidCoordinateToken(z))
            {
                _coordHint.Foreground = new SolidColorBrush(AppTheme.Danger);
                _coordHint.Text = "格式不对：只能填 x / y / z（可带负号），例如 -y,x,z";
                return;
            }

            _coordHint.Foreground = new SolidColorBrush(AppTheme.Accent);
            _coordHint.Text = "将发送：" + Protocol.SetCoordinate(x, y, z);
        }

        private void ConfigValueOnChanged()
        {
            if (_loading)
            {
                return;
            }

            PullConfigFromUi();
            _scene.SetConfig(_config);
            UpdateMountInfo();
            UpdateCoordHint();
            _configStatus.Text = "参数已修改 · 三维示意图实时联动";
        }

        private void CarrierComboOnSelectedIndexChanged()
        {
            if (_loading || _scene == null)
            {
                return;
            }

            bool boat = _carrierCombo.SelectedIndex == 1;
            _scene.SetCarrier(boat ? CarrierType.Boat : CarrierType.Car);
            _configStatus.Text = "载体已切换为" + (boat ? "船" : "车辆");
        }

        private void MountComboOnSelectedIndexChanged()
        {
            if (_loading || _mountCombo.SelectedIndex <= 0)
            {
                return;
            }

            double[] values = { 0, 270, 180, 90, 0 };
            int index = Math.Min(_mountCombo.SelectedIndex, values.Length - 1);
            _headBox.SetValueSilently(values[index]);
            PullConfigFromUi();
            _scene.SetConfig(_config);
            UpdateMountInfo();
            _configStatus.Text = "已按安装方式填入定向基线夹角 " + values[index] + "°";
        }

        private void ResetDefaults()
        {
            _loading = true;
            try
            {
                _mountCombo.SelectedIndex = 0;
                _cxInput.Value = "x";
                _cyInput.Value = "y";
                _czInput.Value = "z";
                _headBox.SetValueSilently(0);
                _gxBox.SetValueSilently(0);
                _gyBox.SetValueSilently(0);
                _gzBox.SetValueSilently(0);
                _pxBox.SetValueSilently(0);
                _pyBox.SetValueSilently(0);
                _pzBox.SetValueSilently(0);
                _baselineBox.SetValueSilently(0);
            }
            finally
            {
                _loading = false;
            }

            PullConfigFromUi();
            _scene.SetConfig(_config);
            UpdateMountInfo();
            UpdateCoordHint();
            _configStatus.Text = "已恢复默认参数（未写入设备）";
        }

        private void UpdateMountInfo()
        {
            if (_mountInfoLabel == null)
            {
                return;
            }

            double angle = _headBox == null ? 0 : _headBox.Value;
            _mountInfoLabel.Text = "判定：" + MountInfo.Describe(angle) + "（" + AppTheme.Fmt(angle) + "°）";
        }

        private void PullConfigFromUi()
        {
            _config.HeadOffset = _headBox.Value;
            _config.GnssX = _gxBox.Value;
            _config.GnssY = _gyBox.Value;
            _config.GnssZ = _gzBox.Value;
            _config.PointX = _pxBox.Value;
            _config.PointY = _pyBox.Value;
            _config.PointZ = _pzBox.Value;
            _config.CoordX = _cxInput.Value;
            _config.CoordY = _cyInput.Value;
            _config.CoordZ = _czInput.Value;
            _config.Baseline = _baselineBox.Value;
        }

        private void SendCustomCommand()
        {
            string text = _commandInput.Value.Trim();
            if (text.Length == 0)
            {
                return;
            }

            if (!text.EndsWith("*ff", StringComparison.OrdinalIgnoreCase))
            {
                text += "*ff";
            }

            if (!_serial.IsOpen)
            {
                _configStatus.Text = "请先连接串口再发送指令";
                return;
            }

            _serial.Send(text);
            _commandInput.Value = string.Empty;
        }

        private Task ShowNoticeAsync(string title, string message)
        {
            var window = new Window
            {
                Title = title,
                Width = 460,
                Height = 220,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Background = new SolidColorBrush(Colors.White),
                CanResize = false
            };

            var panel = new StackPanel
            {
                Margin = new Thickness(20, 18, 20, 18),
                Spacing = 16
            };

            panel.Children.Add(new TextBlock
            {
                Text = message,
                FontSize = AppTheme.FontBody,
                FontFamily = AppTheme.FontUI,
                Foreground = new SolidColorBrush(AppTheme.Text),
                TextWrapping = TextWrapping.Wrap
            });

            var ok = new RButton
            {
                Text = "确定",
                Kind = RButtonKind.Primary,
                Width = 88,
                Height = 30,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            ok.Click += (s, e) => window.Close();
            panel.Children.Add(ok);

            window.Content = panel;
            return window.ShowDialog(this);
        }
    }
}
