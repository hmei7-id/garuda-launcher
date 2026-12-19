using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace GarudaLauncher
{
    public sealed class ControllerCanvas
    {
        private sealed class AnimPart
        {
            public string Key;
            public FrameworkElement Visual;
            public Border GlowBorder;
            public Shape BaseShape;
            public Brush IdleFill;
            public Brush ActiveFill;
            public Brush IdleStroke;
            public Brush ActiveStroke;
            public ScaleTransform Scale;
            public TranslateTransform Translate;
            public Rectangle TriggerFill;
            public double TriggerMaxH;
            public double Amount;
        }

        private sealed class DragGroup
        {
            public string ControlId;
            public Grid Root;
            public double Width;
            public double Height;
            public Border EditFrame;
        }

        private readonly Canvas _canvas;
        private readonly GamepadLayoutConfig _layout;
        private readonly List<BindingItem> _bindings;
        private string _glyphStyle;
        private string _lang;
        private bool _layoutEditMode;

        private readonly Action<string> _onBindKeyClicked;
        private readonly Action _onLayoutChanged;
        private readonly Action _onGuideClicked;

        private readonly Dictionary<string, AnimPart> _parts = new Dictionary<string, AnimPart>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DragGroup> _dragGroups = new Dictionary<string, DragGroup>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Border> _pinBorders = new Dictionary<string, Border>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, TextBlock> _pinTexts = new Dictionary<string, TextBlock>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Line> _pinLines = new Dictionary<string, Line>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, bool> _pinHovered = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        private TranslateTransform _lsKnobOffset;
        private TranslateTransform _rsKnobOffset;
        private double _lsKnobX, _lsKnobY;
        private double _rsKnobX, _rsKnobY;

        private Border _guideBadge;
        private TextBlock _guideBadgeText;
        private string _draggingId = null;
        private Point _dragStartMouse;
        private double _dragStartX, _dragStartY;

        // Cached frozen brushes for zero-allocation 60 Hz UpdateTick
        private static readonly SolidColorBrush BrushGuideBorderActive = BrushFromHex("#FFF43F5E");
        private static readonly SolidColorBrush BrushGuideBorderIdle = BrushFromHex("#FF334155");
        private static readonly SolidColorBrush BrushGuideBgActive = BrushFromHex("#E83B1228");
        private static readonly SolidColorBrush BrushGuideBgIdle = BrushFromHex("#D8101827");
        private static readonly SolidColorBrush BrushGuideFgActive = BrushFromHex("#FFFDA4AF");
        private static readonly SolidColorBrush BrushGuideFgIdle = BrushFromHex("#FF94A3B8");
        private static readonly SolidColorBrush BrushPinBorderActive = BrushFromHex("#FF38BDF8");
        private static readonly SolidColorBrush BrushPinBorderListen = BrushFromHex("#FFF43F5E");
        private static readonly SolidColorBrush BrushPinBorderIdle = BrushFromHex("#FF3B4F70");
        private static readonly SolidColorBrush BrushPinBgActive = BrushFromHex("#F01E2D4A");
        private static readonly SolidColorBrush BrushPinBgListen = BrushFromHex("#E826142A");
        private static readonly SolidColorBrush BrushPinBgIdle = BrushFromHex("#E8121A2A");
        private static readonly SolidColorBrush BrushLineActive = BrushFromHex("#FF38BDF8");
        private static readonly SolidColorBrush BrushLineListen = BrushFromHex("#FFF43F5E");
        private static readonly SolidColorBrush BrushLineIdle = BrushFromHex("#5538BDF8");
        private static readonly SolidColorBrush BrushRowBgActive = BrushFromHex("#3338BDF8");
        private static readonly SolidColorBrush BrushRowBorderActive = BrushFromHex("#FF38BDF8");
        private static readonly SolidColorBrush BrushRowBgListen = BrushFromHex("#2AF43F5E");
        private static readonly SolidColorBrush BrushRowBorderListen = BrushFromHex("#FFF43F5E");

        public Canvas RootElement { get { return _canvas; } }

        public bool LayoutEditMode
        {
            get { return _layoutEditMode; }
            set
            {
                _layoutEditMode = value;
                UpdateEditModeVisuals();
            }
        }

        public ControllerCanvas(
            GamepadLayoutConfig layout,
            List<BindingItem> bindings,
            string glyphStyle,
            string lang,
            bool layoutEditMode,
            Action<string> onBindKeyClicked,
            Action onLayoutChanged,
            Action onGuideClicked)
        {
            _layout = layout ?? new GamepadLayoutConfig();
            _bindings = bindings ?? new List<BindingItem>();
            _glyphStyle = string.IsNullOrEmpty(glyphStyle) ? "xbox" : glyphStyle;
            _lang = string.IsNullOrEmpty(lang) ? "id" : lang;
            _layoutEditMode = layoutEditMode;
            _onBindKeyClicked = onBindKeyClicked;
            _onLayoutChanged = onLayoutChanged;
            _onGuideClicked = onGuideClicked;

            _canvas = new Canvas
            {
                Width = GamepadLayoutConfig.CanvasW,
                Height = GamepadLayoutConfig.CanvasH,
                Background = new RadialGradientBrush(ColorFromHex("#FF1A253B"), ColorFromHex("#FF0D1422")),
                ClipToBounds = true
            };

            BuildDiagram();
            UpdateEditModeVisuals();
        }

        private static Color ColorFromHex(string hex)
        {
            // The pad diagram keeps a dark stage in every launcher palette (its white active strokes need it):
            // warm charcoal for Whiskey's palettes, the original navy for Garuda Klasik.
            var c = (Color)ColorConverter.ConvertFromString(hex);
            return ThemePalette.IsClassic ? c : ThemePalette.MapAs(c, "barrel");
        }

        private static SolidColorBrush BrushFromHex(string hex)
        {
            var b = new SolidColorBrush(ColorFromHex(hex));
            b.Freeze();
            return b;
        }

        private static LinearGradientBrush NeonStripeBrush()
        {
            var g = new LinearGradientBrush();
            g.StartPoint = new Point(0, 0.5);
            g.EndPoint = new Point(1, 0.5);
            g.GradientStops.Add(new GradientStop(ColorFromHex("#FFF43F5E"), 0.0));
            g.GradientStops.Add(new GradientStop(ColorFromHex("#FFA855F7"), 0.5));
            g.GradientStops.Add(new GradientStop(ColorFromHex("#FF38BDF8"), 1.0));
            g.Freeze();
            return g;
        }

        private void BuildDiagram()
        {
            _canvas.Children.Clear();
            _parts.Clear();
            _dragGroups.Clear();
            _pinBorders.Clear();
            _pinTexts.Clear();
            _pinLines.Clear();
            _pinHovered.Clear();

            // Outer frame
            _canvas.Children.Add(new Rectangle
            {
                Width = GamepadLayoutConfig.CanvasW,
                Height = GamepadLayoutConfig.CanvasH,
                Stroke = BrushFromHex("#FF283854"),
                StrokeThickness = 1,
                RadiusX = 10,
                RadiusY = 10,
                IsHitTestVisible = false
            });

            // Shell silhouette
            if (string.Equals(_layout.VisualPreset, "arcade", StringComparison.OrdinalIgnoreCase))
            {
                var deck = new Rectangle
                {
                    Width = 342,
                    Height = 226,
                    RadiusX = 16,
                    RadiusY = 16,
                    Fill = new LinearGradientBrush(ColorFromHex("#FF222E42"), ColorFromHex("#FF121927"), new Point(0.5, 0), new Point(0.5, 1)),
                    Stroke = BrushFromHex("#FF4E6282"),
                    StrokeThickness = 2.0,
                    IsHitTestVisible = false,
                    Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 18, ShadowDepth = 4, Opacity = 0.60 }
                };
                Canvas.SetLeft(deck, 107);
                Canvas.SetTop(deck, 54);
                _canvas.Children.Add(deck);

                var deckStripe = new Rectangle
                {
                    Width = 310,
                    Height = 2.5,
                    RadiusX = 1,
                    RadiusY = 1,
                    Fill = NeonStripeBrush(),
                    Opacity = 0.75,
                    IsHitTestVisible = false
                };
                Canvas.SetLeft(deckStripe, 123);
                Canvas.SetTop(deckStripe, 64);
                _canvas.Children.Add(deckStripe);
            }
            else
            {
                var bodyPath = new Path
                {
                    Data = Geometry.Parse(
                        "M 176,104 C 218,100 338,100 380,104 " +
                        "C 424,108 446,144 454,200 C 460,244 452,292 426,298 " +
                        "C 402,302 384,274 360,256 C 328,250 228,250 196,256 " +
                        "C 172,274 154,302 130,298 C 104,292 96,244 102,200 " +
                        "C 110,144 132,108 176,104 Z"),
                    Fill = new LinearGradientBrush(ColorFromHex("#FF243044"), ColorFromHex("#FF121927"), new Point(0.5, 0), new Point(0.5, 1)),
                    Stroke = BrushFromHex("#FF4E6282"),
                    StrokeThickness = 2.2,
                    IsHitTestVisible = false,
                    Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 20, ShadowDepth = 5, Opacity = 0.65 }
                };
                _canvas.Children.Add(bodyPath);
                _canvas.Children.Add(new Path
                {
                    Data = Geometry.Parse("M 186,112 C 232,109 324,109 370,112"),
                    Stroke = NeonStripeBrush(),
                    StrokeThickness = 2,
                    Opacity = 0.75,
                    IsHitTestVisible = false
                });
            }

            // Pin connector lines behind controls and pins
            for (int i = 0; i < _bindings.Count; i++)
            {
                BindingItem item = _bindings[i];
                double cx = item.BoxX + (item.BoxX < 180 ? 96.0 : (item.BoxX > 400 ? 0.0 : 48.0));
                double cy = item.BoxY + 12.0;
                double px, py;
                _layout.GetBindingPinAnchor(item.Key, out px, out py);

                var line = new Line
                {
                    X1 = cx,
                    Y1 = cy,
                    X2 = px,
                    Y2 = py,
                    Stroke = BrushFromHex("#5538BDF8"),
                    StrokeThickness = 1.0,
                    StrokeDashArray = new DoubleCollection { 2, 2 },
                    IsHitTestVisible = false
                };
                _canvas.Children.Add(line);
                _pinLines[item.Key] = line;
            }

            // Interactive controls (14 draggable groups)
            BuildTrigger("LT");
            BuildTrigger("RT");
            BuildBumper("LB");
            BuildBumper("RB");
            BuildStick("LS");
            BuildStick("RS");
            BuildDpad();
            BuildCenterBtn("View", 38, 20);
            BuildCenterBtn("Menu", 38, 20);
            BuildGuideBtn();
            BuildFaceBtn("Y");
            BuildFaceBtn("X");
            BuildFaceBtn("B");
            BuildFaceBtn("A");

            // Live Guide / PS-Home indicator badge at bottom-right of canvas
            _guideBadge = new Border
            {
                Background = BrushFromHex("#D8101827"),
                BorderBrush = BrushFromHex("#FF334155"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 2, 7, 2),
                IsHitTestVisible = false
            };
            _guideBadgeText = new TextBlock
            {
                Text = Strings.Get(_lang, "key_guide_idle"),
                Foreground = BrushFromHex("#FF94A3B8"),
                FontSize = 9.2,
                FontWeight = FontWeights.SemiBold
            };
            _guideBadge.Child = _guideBadgeText;
            Canvas.SetLeft(_guideBadge, 344);
            Canvas.SetTop(_guideBadge, 318);
            _canvas.Children.Add(_guideBadge);

            // Pin boxes
            for (int i = 0; i < _bindings.Count; i++)
            {
                BindingItem item = _bindings[i];
                var captured = item;
                double bw = 96.0;

                var pin = new Border
                {
                    Width = bw,
                    Height = 24,
                    CornerRadius = new CornerRadius(5),
                    Background = BrushFromHex("#E8121A2A"),
                    BorderBrush = BrushFromHex("#FF3B4F70"),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(5, 0, 5, 0),
                    Cursor = Cursors.Hand
                };
                var pGrid = new Grid();
                pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                string shortKey = FormatPinShortLabel(item.Key);
                pGrid.Children.Add(new TextBlock
                {
                    Text = shortKey + ":",
                    Foreground = BrushFromHex("#FF64748B"),
                    FontSize = 8.4,
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 3, 0)
                });
                var pt = new TextBlock
                {
                    Text = string.IsNullOrEmpty(item.Value) ? "—" : item.Value,
                    Foreground = BrushFromHex("#FF38BDF8"),
                    FontSize = 9.0,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetColumn(pt, 1);
                pGrid.Children.Add(pt);
                pin.Child = pGrid;

                Canvas.SetLeft(pin, item.BoxX);
                Canvas.SetTop(pin, item.BoxY);

                pin.MouseLeftButtonUp += delegate
                {
                    if (!_layoutEditMode && _onBindKeyClicked != null)
                        _onBindKeyClicked(captured.Key);
                };
                pin.MouseEnter += delegate { _pinHovered[captured.Key] = true; };
                pin.MouseLeave += delegate { _pinHovered[captured.Key] = false; };

                _canvas.Children.Add(pin);
                _pinBorders[item.Key] = pin;
                _pinTexts[item.Key] = pt;
            }
        }

        private string FormatPinShortLabel(string key)
        {
            if (key == "MoveUp") return _glyphStyle == "playstation" ? "L3 ↑" : "LS ↑";
            if (key == "MoveDown") return _glyphStyle == "playstation" ? "L3 ↓" : "LS ↓";
            if (key == "MoveLeft") return _glyphStyle == "playstation" ? "L3 ←" : "LS ←";
            if (key == "MoveRight") return _glyphStyle == "playstation" ? "L3 →" : "LS →";
            if (key == "DpadUp") return "DP ↑";
            if (key == "DpadDown") return "DP ↓";
            if (key == "DpadLeft") return "DP ←";
            if (key == "DpadRight") return "DP →";
            return _layout.GetGlyph(key, _glyphStyle);
        }

        private DragGroup CreateDragContainer(string controlId, double w, double h)
        {
            ControlPos pos = _layout.GetPos(controlId);
            var root = new Grid
            {
                Width = w,
                Height = h,
                Cursor = _layoutEditMode ? Cursors.SizeAll : Cursors.Hand
            };
            Canvas.SetLeft(root, pos.X - w / 2.0);
            Canvas.SetTop(root, pos.Y - h / 2.0);

            var editFrame = new Border
            {
                BorderBrush = BrushFromHex("#AA38BDF8"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(6),
                Background = BrushFromHex("#1838BDF8"),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            var grp = new DragGroup
            {
                ControlId = controlId,
                Root = root,
                Width = w,
                Height = h,
                EditFrame = editFrame
            };

            AttachDragHandlers(grp);
            _dragGroups[controlId] = grp;
            _canvas.Children.Add(root);
            return grp;
        }

        private void AttachDragHandlers(DragGroup grp)
        {
            grp.Root.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (!_layoutEditMode) return;
                _draggingId = grp.ControlId;
                _dragStartMouse = e.GetPosition(_canvas);
                ControlPos cur = _layout.GetPos(grp.ControlId);
                _dragStartX = cur.X;
                _dragStartY = cur.Y;
                grp.Root.CaptureMouse();
                e.Handled = true;
            };

            grp.Root.MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (!_layoutEditMode || _draggingId != grp.ControlId) return;
                Point pt = e.GetPosition(_canvas);
                double nx = GamepadLayoutConfig.ClampX(_dragStartX + (pt.X - _dragStartMouse.X));
                double ny = GamepadLayoutConfig.ClampY(_dragStartY + (pt.Y - _dragStartMouse.Y));
                _layout.SetPos(grp.ControlId, nx, ny);
                Canvas.SetLeft(grp.Root, nx - grp.Width / 2.0);
                Canvas.SetTop(grp.Root, ny - grp.Height / 2.0);
                UpdatePinLinesForControl(grp.ControlId);
                e.Handled = true;
            };

            grp.Root.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (_layoutEditMode && _draggingId == grp.ControlId)
                {
                    _draggingId = null;
                    try { grp.Root.ReleaseMouseCapture(); } catch { }
                    if (_onLayoutChanged != null) _onLayoutChanged();
                    e.Handled = true;
                }
            };
        }

        private static TransformGroup CreateAnimTransforms(out ScaleTransform sc, out TranslateTransform tr)
        {
            sc = new ScaleTransform(1.0, 1.0);
            tr = new TranslateTransform(0.0, 0.0);
            var tg = new TransformGroup();
            tg.Children.Add(sc);
            tg.Children.Add(tr);
            return tg;
        }

        private void BuildTrigger(string key)
        {
            double w = 62, h = 28;
            DragGroup grp = CreateDragContainer(key, w, h);

            ScaleTransform sc;
            TranslateTransform tr;
            var animHost = new Grid
            {
                Width = 58,
                Height = 24,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = CreateAnimTransforms(out sc, out tr)
            };

            var idleFill = BrushFromHex("#FF222E42");
            var activeFill = BrushFromHex("#FF3B215E");
            var idleStroke = BrushFromHex("#FF475569");
            var activeStroke = BrushFromHex("#FFA855F7");

            var track = new Border
            {
                CornerRadius = new CornerRadius(7),
                Background = idleFill,
                BorderBrush = idleStroke,
                BorderThickness = new Thickness(1.6),
                ClipToBounds = true
            };

            var fillGrid = new Grid();
            var fillRect = new Rectangle
            {
                Height = 0,
                VerticalAlignment = VerticalAlignment.Bottom,
                Fill = new LinearGradientBrush(ColorFromHex("#FFA855F7"), ColorFromHex("#FF38BDF8"), new Point(0.5, 1), new Point(0.5, 0)),
                RadiusX = 5,
                RadiusY = 5
            };
            fillGrid.Children.Add(fillRect);
            fillGrid.Children.Add(new TextBlock
            {
                Text = _layout.GetGlyph(key, _glyphStyle),
                Foreground = BrushFromHex("#FFF1F5F9"),
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            track.Child = fillGrid;
            animHost.Children.Add(track);

            animHost.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (_layoutEditMode) return;
                if (_onBindKeyClicked != null) _onBindKeyClicked(key);
                e.Handled = true;
            };

            grp.Root.Children.Add(animHost);
            grp.Root.Children.Add(grp.EditFrame);

            _parts[key] = new AnimPart
            {
                Key = key,
                Visual = animHost,
                GlowBorder = track,
                IdleFill = idleFill,
                ActiveFill = activeFill,
                IdleStroke = idleStroke,
                ActiveStroke = activeStroke,
                Scale = sc,
                Translate = tr,
                TriggerFill = fillRect,
                TriggerMaxH = 22.0
            };
        }

        private void BuildBumper(string key)
        {
            double w = 82, h = 24;
            DragGroup grp = CreateDragContainer(key, w, h);

            ScaleTransform sc;
            TranslateTransform tr;
            var animHost = new Grid
            {
                Width = 78,
                Height = 20,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = CreateAnimTransforms(out sc, out tr)
            };

            var idleFill = BrushFromHex("#FF2D3B50");
            var activeFill = BrushFromHex("#FF0284C7");
            var idleStroke = BrushFromHex("#FF64748B");
            var activeStroke = BrushFromHex("#FF38BDF8");

            var bd = new Border
            {
                CornerRadius = new CornerRadius(9),
                Background = idleFill,
                BorderBrush = idleStroke,
                BorderThickness = new Thickness(1.6)
            };
            bd.Child = new TextBlock
            {
                Text = _layout.GetGlyph(key, _glyphStyle),
                Foreground = BrushFromHex("#FFF1F5F9"),
                FontSize = 10.2,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            animHost.Children.Add(bd);

            animHost.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (_layoutEditMode) return;
                if (_onBindKeyClicked != null) _onBindKeyClicked(key);
                e.Handled = true;
            };

            grp.Root.Children.Add(animHost);
            grp.Root.Children.Add(grp.EditFrame);

            _parts[key] = new AnimPart
            {
                Key = key,
                Visual = animHost,
                GlowBorder = bd,
                IdleFill = idleFill,
                ActiveFill = activeFill,
                IdleStroke = idleStroke,
                ActiveStroke = activeStroke,
                Scale = sc,
                Translate = tr
            };
        }

        private void BuildStick(string key)
        {
            double w = 54, h = 54;
            DragGroup grp = CreateDragContainer(key, w, h);

            var socket = new Ellipse
            {
                Width = 48,
                Height = 48,
                Fill = BrushFromHex("#FF0E1420"),
                Stroke = BrushFromHex("#FF475569"),
                StrokeThickness = 2.0
            };
            grp.Root.Children.Add(socket);

            var innerRing = new Ellipse
            {
                Width = 36,
                Height = 36,
                Stroke = BrushFromHex("#3364748B"),
                StrokeThickness = 1.0,
                IsHitTestVisible = false
            };
            grp.Root.Children.Add(innerRing);

            ScaleTransform sc;
            TranslateTransform clickTr;
            var knobOffset = new TranslateTransform(0.0, 0.0);
            var tg = new TransformGroup();
            tg.Children.Add(sc = new ScaleTransform(1.0, 1.0));
            tg.Children.Add(clickTr = new TranslateTransform(0.0, 0.0));
            tg.Children.Add(knobOffset);

            var idleFill = BrushFromHex("#FF334155");
            var activeFill = BrushFromHex("#FF0284C7");
            var idleStroke = BrushFromHex("#FF94A3B8");
            var activeStroke = BrushFromHex("#FF38BDF8");

            var knobGrid = new Grid
            {
                Width = 34,
                Height = 34,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = tg
            };
            var knobShape = new Ellipse
            {
                Width = 34,
                Height = 34,
                Fill = idleFill,
                Stroke = idleStroke,
                StrokeThickness = 1.8
            };
            knobGrid.Children.Add(knobShape);
            knobGrid.Children.Add(new TextBlock
            {
                Text = _layout.GetGlyph(key, _glyphStyle),
                Foreground = BrushFromHex("#FFE2E8F0"),
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            });

            knobGrid.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (_layoutEditMode) return;
                if (_onBindKeyClicked != null) _onBindKeyClicked(key);
                e.Handled = true;
            };

            grp.Root.Children.Add(knobGrid);
            grp.Root.Children.Add(grp.EditFrame);

            if (key == "LS") _lsKnobOffset = knobOffset;
            else _rsKnobOffset = knobOffset;

            _parts[key] = new AnimPart
            {
                Key = key,
                Visual = knobGrid,
                BaseShape = knobShape,
                IdleFill = idleFill,
                ActiveFill = activeFill,
                IdleStroke = idleStroke,
                ActiveStroke = activeStroke,
                Scale = sc,
                Translate = clickTr
            };
        }

        private void BuildDpad()
        {
            double w = 54, h = 54;
            DragGroup grp = CreateDragContainer("Dpad", w, h);

            var dish = new Ellipse
            {
                Width = 50,
                Height = 50,
                Fill = BrushFromHex("#FF0E1420"),
                Stroke = BrushFromHex("#FF475569"),
                StrokeThickness = 1.6
            };
            grp.Root.Children.Add(dish);

            var dpadCanvas = new Canvas { Width = w, Height = h };
            AddDpadSegment(dpadCanvas, "DpadUp", 20, 4, 14, 16);
            AddDpadSegment(dpadCanvas, "DpadDown", 20, 34, 14, 16);
            AddDpadSegment(dpadCanvas, "DpadLeft", 4, 20, 16, 14);
            AddDpadSegment(dpadCanvas, "DpadRight", 34, 20, 16, 14);

            // Center pivot cap
            var cap = new Ellipse
            {
                Width = 12,
                Height = 12,
                Fill = BrushFromHex("#FF1E293B"),
                Stroke = BrushFromHex("#FF475569"),
                StrokeThickness = 1.0,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(cap, 21);
            Canvas.SetTop(cap, 21);
            dpadCanvas.Children.Add(cap);

            grp.Root.Children.Add(dpadCanvas);
            grp.Root.Children.Add(grp.EditFrame);
        }

        private void AddDpadSegment(Canvas parent, string key, double x, double y, double w, double h)
        {
            ScaleTransform sc;
            TranslateTransform tr;
            var idleFill = BrushFromHex("#FF334155");
            var activeFill = BrushFromHex("#FF38BDF8");
            var idleStroke = BrushFromHex("#FF475569");
            var activeStroke = BrushFromHex("#FFBAE6FD");

            var rect = new Rectangle
            {
                Width = w,
                Height = h,
                RadiusX = 3,
                RadiusY = 3,
                Fill = idleFill,
                Stroke = idleStroke,
                StrokeThickness = 1.0,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = CreateAnimTransforms(out sc, out tr)
            };
            Canvas.SetLeft(rect, x);
            Canvas.SetTop(rect, y);

            rect.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (_layoutEditMode) return;
                if (_onBindKeyClicked != null) _onBindKeyClicked(key);
                e.Handled = true;
            };

            parent.Children.Add(rect);

            _parts[key] = new AnimPart
            {
                Key = key,
                Visual = rect,
                BaseShape = rect,
                IdleFill = idleFill,
                ActiveFill = activeFill,
                IdleStroke = idleStroke,
                ActiveStroke = activeStroke,
                Scale = sc,
                Translate = tr
            };
        }

        private void BuildCenterBtn(string key, double w, double h)
        {
            DragGroup grp = CreateDragContainer(key, w + 4, h + 4);

            ScaleTransform sc;
            TranslateTransform tr;
            var host = new Grid
            {
                Width = w,
                Height = h,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = CreateAnimTransforms(out sc, out tr)
            };

            var idleFill = BrushFromHex("#FF1E293B");
            var activeFill = BrushFromHex("#FF0284C7");
            var idleStroke = BrushFromHex("#FF94A3B8");
            var activeStroke = BrushFromHex("#FF38BDF8");

            var bd = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = idleFill,
                BorderBrush = idleStroke,
                BorderThickness = new Thickness(1.4)
            };
            bd.Child = new TextBlock
            {
                Text = _layout.GetGlyph(key, _glyphStyle),
                Foreground = BrushFromHex("#FFE2E8F0"),
                FontSize = 8.4,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            host.Children.Add(bd);

            host.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (_layoutEditMode) return;
                if (_onBindKeyClicked != null) _onBindKeyClicked(key);
                e.Handled = true;
            };

            grp.Root.Children.Add(host);
            grp.Root.Children.Add(grp.EditFrame);

            _parts[key] = new AnimPart
            {
                Key = key,
                Visual = host,
                GlowBorder = bd,
                IdleFill = idleFill,
                ActiveFill = activeFill,
                IdleStroke = idleStroke,
                ActiveStroke = activeStroke,
                Scale = sc,
                Translate = tr
            };
        }

        private void BuildGuideBtn()
        {
            double size = 34;
            DragGroup grp = CreateDragContainer("Guide", size + 4, size + 4);

            ScaleTransform sc;
            TranslateTransform tr;
            var host = new Grid
            {
                Width = size,
                Height = size,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = CreateAnimTransforms(out sc, out tr)
            };

            var idleFill = BrushFromHex("#FF111827");
            var activeFill = BrushFromHex("#FF7C3AED");
            var idleStroke = NeonStripeBrush();
            var activeStroke = BrushFromHex("#FFF43F5E");

            var bd = new Border
            {
                CornerRadius = new CornerRadius(size / 2.0),
                Background = idleFill,
                BorderBrush = idleStroke,
                BorderThickness = new Thickness(2.4)
            };
            string lbl = _glyphStyle == "playstation" ? "PS" : (_glyphStyle == "nintendo" ? "⌂" : "G");
            bd.Child = new TextBlock
            {
                Text = lbl,
                Foreground = BrushFromHex("#FFF1F5F9"),
                FontSize = lbl.Length > 1 ? 11.5 : 14.5,
                FontWeight = FontWeights.Black,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            host.Children.Add(bd);

            host.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (_layoutEditMode) return;
                if (_onGuideClicked != null) _onGuideClicked();
                e.Handled = true;
            };

            grp.Root.Children.Add(host);
            grp.Root.Children.Add(grp.EditFrame);

            _parts["Guide"] = new AnimPart
            {
                Key = "Guide",
                Visual = host,
                GlowBorder = bd,
                IdleFill = idleFill,
                ActiveFill = activeFill,
                IdleStroke = idleStroke,
                ActiveStroke = activeStroke,
                Scale = sc,
                Translate = tr
            };
        }

        private void BuildFaceBtn(string key)
        {
            double size = 26;
            DragGroup grp = CreateDragContainer(key, size + 4, size + 4);

            ScaleTransform sc;
            TranslateTransform tr;
            var host = new Grid
            {
                Width = size,
                Height = size,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = CreateAnimTransforms(out sc, out tr)
            };

            string colorHex = _layout.GetButtonColorHex(key, _glyphStyle);
            var accent = BrushFromHex(colorHex);
            var idleFill = BrushFromHex("#FF111827");
            var activeFill = accent;
            var idleStroke = accent;
            var activeStroke = Brushes.White;

            var el = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = idleFill,
                Stroke = idleStroke,
                StrokeThickness = 2.4
            };
            var tx = new TextBlock
            {
                Text = _layout.GetGlyph(key, _glyphStyle),
                Foreground = accent,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };

            host.Children.Add(el);
            host.Children.Add(tx);

            host.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (_layoutEditMode) return;
                if (_onBindKeyClicked != null) _onBindKeyClicked(key);
                e.Handled = true;
            };

            grp.Root.Children.Add(host);
            grp.Root.Children.Add(grp.EditFrame);

            _parts[key] = new AnimPart
            {
                Key = key,
                Visual = host,
                BaseShape = el,
                IdleFill = idleFill,
                ActiveFill = activeFill,
                IdleStroke = idleStroke,
                ActiveStroke = activeStroke,
                Scale = sc,
                Translate = tr
            };
        }

        private void UpdateEditModeVisuals()
        {
            foreach (var kv in _dragGroups)
            {
                kv.Value.Root.Cursor = _layoutEditMode ? Cursors.SizeAll : Cursors.Hand;
                kv.Value.EditFrame.Visibility = _layoutEditMode ? Visibility.Visible : Visibility.Collapsed;
            }
            foreach (var kv in _pinBorders)
            {
                kv.Value.IsHitTestVisible = !_layoutEditMode;
                kv.Value.Opacity = _layoutEditMode ? 0.45 : 1.0;
            }
            foreach (var kv in _pinLines)
            {
                kv.Value.Opacity = _layoutEditMode ? 0.45 : 1.0;
            }
        }

        private void UpdatePinLinesForControl(string controlId)
        {
            if (controlId == "LS")
            {
                UpdateSinglePinLine("MoveUp");
                UpdateSinglePinLine("MoveDown");
                UpdateSinglePinLine("MoveLeft");
                UpdateSinglePinLine("MoveRight");
                UpdateSinglePinLine("LS");
            }
            else if (controlId == "Dpad")
            {
                UpdateSinglePinLine("DpadUp");
                UpdateSinglePinLine("DpadDown");
                UpdateSinglePinLine("DpadLeft");
                UpdateSinglePinLine("DpadRight");
            }
            else
            {
                UpdateSinglePinLine(controlId);
            }
        }

        private void UpdateSinglePinLine(string bindingKey)
        {
            Line line;
            if (!_pinLines.TryGetValue(bindingKey, out line)) return;
            double px, py;
            _layout.GetBindingPinAnchor(bindingKey, out px, out py);
            line.X2 = px;
            line.Y2 = py;
        }

        public void SyncPositionsFromLayout()
        {
            foreach (var kv in _dragGroups)
            {
                ControlPos pos = _layout.GetPos(kv.Key);
                Canvas.SetLeft(kv.Value.Root, pos.X - kv.Value.Width / 2.0);
                Canvas.SetTop(kv.Value.Root, pos.Y - kv.Value.Height / 2.0);
            }
            for (int i = 0; i < _bindings.Count; i++)
                UpdateSinglePinLine(_bindings[i].Key);
        }

        private static double SafeFinite(double v, double min, double max)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return 0.0;
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        public void RefreshBindingTexts(BindingItem listeningItem)
        {
            for (int i = 0; i < _bindings.Count; i++)
            {
                BindingItem it = _bindings[i];
                string d = string.IsNullOrEmpty(it.Value) ? "—" : it.Value;
                TextBlock pt;
                if (_pinTexts.TryGetValue(it.Key, out pt)) pt.Text = d;
                Border bd;
                if (_pinBorders.TryGetValue(it.Key, out bd))
                {
                    if (listeningItem == it)
                    {
                        bd.BorderBrush = BrushPinBorderListen;
                        bd.Background = BrushPinBgListen;
                    }
                    else
                    {
                        bd.BorderBrush = BrushPinBorderIdle;
                        bd.Background = BrushPinBgIdle;
                    }
                }
            }
        }

        public void UpdateTick(GamepadSnapshot snap, BindingItem listeningItem, Dictionary<string, Border> rowBorders)
        {
            bool connected = (snap != null && snap.Connected);
            double ltVal = connected ? SafeFinite(snap.LeftTrigger, 0.0, 1.0) : 0.0;
            double rtVal = connected ? SafeFinite(snap.RightTrigger, 0.0, 1.0) : 0.0;
            double lxVal = connected ? SafeFinite(snap.LeftX, -1.0, 1.0) : 0.0;
            double lyVal = connected ? SafeFinite(snap.LeftY, -1.0, 1.0) : 0.0;
            double rxVal = connected ? SafeFinite(snap.RightX, -1.0, 1.0) : 0.0;
            double ryVal = connected ? SafeFinite(snap.RightY, -1.0, 1.0) : 0.0;

            // 1. Animate all 17 controller inputs at ~60 Hz
            foreach (var kv in _parts)
            {
                AnimPart p = kv.Value;
                double target = 0.0;
                if (connected)
                {
                    if (p.Key == "LT") target = ltVal;
                    else if (p.Key == "RT") target = rtVal;
                    else target = snap.IsPressed(p.Key) ? 1.0 : 0.0;
                }

                if (p.TriggerFill != null)
                {
                    p.Amount += (target - p.Amount) * (target > p.Amount ? 0.65 : 0.45);
                    if (p.Amount < 0.005) p.Amount = 0.0;
                    p.TriggerFill.Height = p.TriggerMaxH * SafeFinite(p.Amount, 0.0, 1.0);
                }
                else
                {
                    p.Amount += (target - p.Amount) * (target > p.Amount ? 0.55 : 0.35);
                    if (p.Amount < 0.01) p.Amount = 0.0;
                    if (p.Amount > 0.99) p.Amount = 1.0;
                }

                double s = 1.0 - 0.11 * p.Amount;
                p.Scale.ScaleX = s;
                p.Scale.ScaleY = s;
                p.Translate.Y = 1.6 * p.Amount;

                bool active = (p.TriggerFill != null) ? (p.Amount > 0.10) : (p.Amount > 0.28);
                if (p.GlowBorder != null)
                {
                    p.GlowBorder.Background = active ? p.ActiveFill : p.IdleFill;
                    p.GlowBorder.BorderBrush = active ? p.ActiveStroke : p.IdleStroke;
                }
                if (p.BaseShape != null)
                {
                    p.BaseShape.Fill = active ? p.ActiveFill : p.IdleFill;
                    p.BaseShape.Stroke = active ? p.ActiveStroke : p.IdleStroke;
                    if (p.Visual is Grid)
                    {
                        var g = (Grid)p.Visual;
                        if (g.Children.Count > 1 && g.Children[1] is TextBlock)
                        {
                            var tb = (TextBlock)g.Children[1];
                            if (p.Key.Length == 1)
                                tb.Foreground = active ? Brushes.White : p.IdleStroke;
                        }
                    }
                }
            }

            // 2. Smooth 2D stick deflection
            double targetLx = lxVal * 12.0;
            double targetLy = -lyVal * 12.0;
            double targetRx = rxVal * 12.0;
            double targetRy = -ryVal * 12.0;
            _lsKnobX += (targetLx - _lsKnobX) * 0.65;
            _lsKnobY += (targetLy - _lsKnobY) * 0.65;
            _rsKnobX += (targetRx - _rsKnobX) * 0.65;
            _rsKnobY += (targetRy - _rsKnobY) * 0.65;
            if (_lsKnobOffset != null) { _lsKnobOffset.X = _lsKnobX; _lsKnobOffset.Y = _lsKnobY; }
            if (_rsKnobOffset != null) { _rsKnobOffset.X = _rsKnobX; _rsKnobOffset.Y = _rsKnobY; }

            // 3. Guide / PS-Home live badge
            if (_guideBadge != null && _guideBadgeText != null)
            {
                bool guideDown = connected && snap.IsPressed("Guide");
                _guideBadge.BorderBrush = guideDown ? BrushGuideBorderActive : BrushGuideBorderIdle;
                _guideBadge.Background = guideDown ? BrushGuideBgActive : BrushGuideBgIdle;
                _guideBadgeText.Text = Strings.Get(_lang, guideDown ? "key_guide_live" : "key_guide_idle");
                _guideBadgeText.Foreground = guideDown ? BrushGuideFgActive : BrushGuideFgIdle;
            }

            // 4. Pin overlays, connector lines, and right-hand table rows
            for (int i = 0; i < _bindings.Count; i++)
            {
                BindingItem it = _bindings[i];
                bool pressed = connected && snap.IsPressed(it.Key);
                bool listening = (listeningItem == it);
                bool hovered;
                _pinHovered.TryGetValue(it.Key, out hovered);

                Border pin;
                if (_pinBorders.TryGetValue(it.Key, out pin))
                {
                    if (pressed)
                    {
                        pin.BorderBrush = BrushPinBorderActive;
                        pin.Background = BrushPinBgActive;
                    }
                    else if (listening)
                    {
                        pin.BorderBrush = BrushPinBorderListen;
                        pin.Background = BrushPinBgListen;
                    }
                    else if (hovered)
                    {
                        pin.BorderBrush = BrushPinBorderActive;
                        pin.Background = BrushPinBgIdle;
                    }
                    else
                    {
                        pin.BorderBrush = BrushPinBorderIdle;
                        pin.Background = BrushPinBgIdle;
                    }
                }

                Line line;
                if (_pinLines.TryGetValue(it.Key, out line))
                {
                    if (pressed)
                    {
                        line.Stroke = BrushLineActive;
                        line.StrokeThickness = 1.8;
                    }
                    else if (listening)
                    {
                        line.Stroke = BrushLineListen;
                        line.StrokeThickness = 1.6;
                    }
                    else
                    {
                        line.Stroke = BrushLineIdle;
                        line.StrokeThickness = 1.0;
                    }
                }

                if (rowBorders != null)
                {
                    Border rb;
                    if (rowBorders.TryGetValue(it.Key, out rb))
                    {
                        if (pressed)
                        {
                            rb.Background = BrushRowBgActive;
                            rb.BorderBrush = BrushRowBorderActive;
                        }
                        else if (listening)
                        {
                            rb.Background = BrushRowBgListen;
                            rb.BorderBrush = BrushRowBorderListen;
                        }
                        else
                        {
                            rb.Background = Brushes.Transparent;
                            rb.BorderBrush = Brushes.Transparent;
                        }
                    }
                }
            }
        }
    }
}
