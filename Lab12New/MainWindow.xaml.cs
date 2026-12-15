using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace Lab12New
{
    /// <summary>
    /// Главное окно приложения Lab12New.
    /// Реализованы все пункты задания (1–5) и «вариант 2» — анимация фигуры
    /// (Rectangle) с помощью PathAnimation.
    /// </summary>
    public partial class MainWindow : Window
    {
        // Состояние анимации (вариант 2)
        private readonly TranslateTransform _animatedTranslate = new TranslateTransform();
        private readonly RotateTransform _animatedRotate = new RotateTransform();
        private Storyboard? _animationStoryboard;

        public MainWindow()
        {
            InitializeComponent();
            MediaPlayer.MediaFailed += OnMediaFailed;
            InitializeDrawingToolbar();
            InitializeGraphics();
            InitializeAnimationArea();
        }

        /// <summary>
        /// Сообщение, если выбранный файл не удаётся воспроизвести.
        /// </summary>
        private void OnMediaFailed(object sender, ExceptionRoutedEventArgs e)
        {
            MessageBox.Show(this,
                "Не удалось воспроизвести выбранный файл.\n" + e.ErrorException.Message,
                "Lab12New",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        // ------------------------------------------------------------------
        // 1. Воспроизведение музыки (MediaElement)
        // ------------------------------------------------------------------
        private void BtnOpenAudio_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите аудиофайл",
                Filter = "Аудиофайлы (*.mp3;*.wav;*.wma;*.m4a;*.flac;*.ogg)|*.mp3;*.wav;*.wma;*.m4a;*.flac;*.ogg|Все файлы (*.*)|*.*",
                CheckFileExists = true
            };

            if (dialog.ShowDialog(this) != true)
                return;

            try
            {
                MediaPlayer.Stop();
                MediaPlayer.Source = new Uri(dialog.FileName);
                MediaPlayer.LoadedBehavior = MediaState.Manual;
                TxtTrack.Text = "Трек: " + Path.GetFileName(dialog.FileName);
                MediaPlayer.Play();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Не удалось открыть аудиофайл:\n" + ex.Message,
                    "Lab12New",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void BtnPlay_Click(object sender, RoutedEventArgs e)
        {
            if (MediaPlayer.Source == null)
            {
                BtnOpenAudio_Click(sender, e);
                return;
            }
            MediaPlayer.Play();
        }

        private void BtnPause_Click(object sender, RoutedEventArgs e)
        {
            MediaPlayer.Pause();
        }

        private void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            MediaPlayer.Stop();
        }

        // ------------------------------------------------------------------
        // 2. Отображение изображения (Image + OpenFileDialog)
        // ------------------------------------------------------------------
        private void BtnOpenImage_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите изображение",
                Filter = "Изображения (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Все файлы (*.*)|*.*",
                CheckFileExists = true
            };

            if (dialog.ShowDialog(this) != true)
                return;

            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(dialog.FileName);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();

                MainImage.Source = bitmap;
                ImgPlaceholder.Visibility = Visibility.Collapsed;
                TxtImageName.Text = Path.GetFileName(dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Не удалось загрузить изображение:\n" + ex.Message,
                    "Lab12New",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        // ------------------------------------------------------------------
        // 3. Рисование с помощью InkCanvas
        // ------------------------------------------------------------------
        private void InitializeDrawingToolbar()
        {
            DrawingCanvas.DefaultDrawingAttributes.Color = Brushes.Black;
            DrawingCanvas.DefaultDrawingAttributes.Width = 3;
            DrawingCanvas.DefaultDrawingAttributes.Height = 3;
            DrawingCanvas.DefaultDrawingAttributes.IsHighlighter = false;
            DrawingCanvas.DefaultDrawingAttributes.IgnorePressure = true;

            // Цвета штрихов.
            CboColor.ItemsSource = new[]
            {
                Brushes.Black,
                Brushes.DarkRed,
                Brushes.Blue,
                Brushes.Green,
                Brushes.Purple,
                Brushes.Orange
            };
            CboColor.SelectedIndex = 0;

            // Толщина линии.
            CboWidth.ItemsSource = new[] { 1.0, 2.0, 3.0, 5.0, 8.0, 12.0 };
            CboWidth.SelectedIndex = 2;
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            DrawingCanvas.Strokes.Clear();
        }

        // Переключение режимов рисования (свойство EditingMode).
        private void CboTool_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CboTool.SelectedIndex < 0)
                return;

            DrawingCanvas.EditingMode = CboTool.SelectedIndex switch
            {
                1 => InkCanvasEditingMode.EraseByPoint,
                2 => InkCanvasEditingMode.InkRectangle,
                3 => InkCanvasEditingMode.InkEllipse,
                4 => InkCanvasEditingMode.InkPolygon,
                _ => InkCanvasEditingMode.Ink
            };
        }

        private void CboColor_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CboColor.SelectedItem is Brush brush)
            {
                DrawingCanvas.DefaultDrawingAttributes.Color = brush;
            }
        }

        private void CboWidth_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CboWidth.SelectedItem is double width)
            {
                DrawingCanvas.DefaultDrawingAttributes.Width = width;
                DrawingCanvas.DefaultDrawingAttributes.Height = width;
            }
        }

        // ------------------------------------------------------------------
        // 4. Главный объект: Path + PathGeometry (цикл фигур) и изменение размера
        // ------------------------------------------------------------------
        private void InitializeGraphics()
        {
            TxtSizeValue.Text = ((int)Math.Round(SizeSlider.Value)).ToString();
            SizeSlider.ValueChanged += (s, e) =>
            {
                TxtSizeValue.Text = ((int)Math.Round(SizeSlider.Value)).ToString();
                RebuildMainPath();
            };
            MainGraphicsHost.SizeChanged += (s, e) => RebuildMainPath();
        }

        private void RebuildMainPath()
        {
            if (MainGraphicsHost.ActualWidth < 40 || MainGraphicsHost.ActualHeight < 40)
                return;

            double width = MainGraphicsHost.ActualWidth;
            double height = MainGraphicsHost.ActualHeight;
            double maxSize = Math.Min(width, height) - 24;
            double size = Math.Max(60, Math.Min(SizeSlider.Value, maxSize));
            double centerX = width / 2.0;
            double centerY = height / 2.0;
            double radius = size / 2.0;

            var geometry = new PathGeometry();

            // 1) Круг — замкнутая фигура, построенная из двух дуг.
            var circleFigure = new PathFigure
            {
                IsClosed = true,
                IsFilled = true,
                StartPoint = new Point(centerX + radius, centerY)
            };
            circleFigure.Segments.Add(new ArcSegment
            {
                Point = new Point(centerX - radius, centerY),
                Size = new Size(radius, radius),
                RotationAngle = 0,
                IsLargeArc = false,
                SweepDirection = SweepDirection.CounterClockwise
            });
            circleFigure.Segments.Add(new ArcSegment
            {
                Point = new Point(centerX + radius, centerY),
                Size = new Size(radius, radius),
                RotationAngle = 0,
                IsLargeArc = false,
                SweepDirection = SweepDirection.CounterClockwise
            });
            geometry.Figures.Add(circleFigure);

            // 2) Пятиугольник — цикл соединённых линий (LineSegment).
            const int sides = 5;
            double polygonRadius = radius * 0.72;
            var polygonFigure = new PathFigure
            {
                IsClosed = true,
                IsFilled = false,
                StartPoint = new Point(centerX, centerY - polygonRadius)
            };
            for (int i = 1; i <= sides; i++)
            {
                double angle = -Math.PI / 2.0 + (2.0 * Math.PI * i) / sides;
                polygonFigure.Segments.Add(new LineSegment
                {
                    Point = new Point(centerX + polygonRadius * Math.Cos(angle),
                                      centerY + polygonRadius * Math.Sin(angle))
                });
            }
            geometry.Figures.Add(polygonFigure);

            MainPath.Data = geometry;
        }

        // ------------------------------------------------------------------
        // 5. Вариант 2: кнопка запускает анимацию фигуры (Rectangle)
        //    движением вдоль геометрического пути (PathAnimation).
        // ------------------------------------------------------------------
        private void InitializeAnimationArea()
        {
            var transformGroup = new TransformGroup();
            transformGroup.Children.Add(_animatedTranslate);
            transformGroup.Children.Add(_animatedRotate);
            AnimatedRectangle.RenderTransform = transformGroup;

            AnimationHost.SizeChanged += (s, e) => RebuildAnimationGuide();
            RebuildAnimationGuide();
        }

        /// <summary>
        /// Замкнутый «прямоугольник со скруглениями» — путь, вдоль которого
        /// движется фигура.
        /// </summary>
        private PathGeometry? BuildLoopGeometry(double width, double height)
        {
            const double margin = 24;
            double left = margin;
            double top = margin;
            double right = width - margin;
            double bottom = height - margin;

            if (right - left < 60 || bottom - top < 60)
                return null;

            double radius = Math.Min(70, (right - left) / 4.0, (bottom - top) / 4.0);

            var geometry = new PathGeometry();
            var figure = new PathFigure
            {
                IsClosed = true,
                StartPoint = new Point(left + radius, top)
            };
            figure.Segments.Add(new LineSegment { Point = new Point(right - radius, top) });
            figure.Segments.Add(new ArcSegment
            {
                Point = new Point(right, top + radius),
                Size = new Size(radius, radius),
                SweepDirection = SweepDirection.Clockwise
            });
            figure.Segments.Add(new LineSegment { Point = new Point(right, bottom - radius) });
            figure.Segments.Add(new ArcSegment
            {
                Point = new Point(right - radius, bottom),
                Size = new Size(radius, radius),
                SweepDirection = SweepDirection.Clockwise
            });
            figure.Segments.Add(new LineSegment { Point = new Point(left + radius, bottom) });
            figure.Segments.Add(new ArcSegment
            {
                Point = new Point(left, bottom - radius),
                Size = new Size(radius, radius),
                SweepDirection = SweepDirection.Clockwise
            });
            figure.Segments.Add(new LineSegment { Point = new Point(left, top + radius) });
            figure.Segments.Add(new ArcSegment
            {
                Point = new Point(left + radius, top),
                Size = new Size(radius, radius),
                SweepDirection = SweepDirection.Clockwise
            });
            geometry.Figures.Add(figure);
            return geometry;
        }

        private void RebuildAnimationGuide()
        {
            if (AnimationHost.ActualWidth < 80 || AnimationHost.ActualHeight < 80)
                return;

            var geometry = BuildLoopGeometry(AnimationHost.ActualWidth, AnimationHost.ActualHeight);
            if (geometry == null)
                return;

            AnimationGuidePath.Data = geometry;

            if (_animationStoryboard == null)
            {
                _animatedTranslate.X = 40;
                _animatedTranslate.Y = 40;
                _animatedRotate.Angle = 0;
            }
        }

        private void BtnAnimateRectangle_Click(object sender, RoutedEventArgs e)
        {
            // Повторный клик останавливает текущую анимацию.
            if (_animationStoryboard != null)
            {
                _animationStoryboard.Stop();
                _animationStoryboard = null;
                BtnAnimateRectangle.Content = "Анимировать фигуру (PathAnimation)";
                _animatedTranslate.X = 40;
                _animatedTranslate.Y = 40;
                _animatedRotate.Angle = 0;
                return;
            }

            if (AnimationHost.ActualWidth < 80 || AnimationHost.ActualHeight < 80)
                return;

            var geometry = BuildLoopGeometry(AnimationHost.ActualWidth, AnimationHost.ActualHeight);
            if (geometry == null)
                return;

            var storyboard = new Storyboard
            {
                RepeatBehavior = ChkLoop.IsChecked == true ? RepeatBehavior.Forever : RepeatBehavior.None
            };

            // Движение по X и Y координатам пути.
            var moveX = new DoubleAnimationUsingPath
            {
                PathGeometry = geometry,
                Source = PathAnimationSource.X,
                Duration = TimeSpan.FromSeconds(8)
            };
            var moveY = new DoubleAnimationUsingPath
            {
                PathGeometry = geometry,
                Source = PathAnimationSource.Y,
                Duration = TimeSpan.FromSeconds(8)
            };
            Storyboard.SetTarget(moveX, _animatedTranslate);
            Storyboard.SetTargetProperty(moveX, new PropertyPath(TranslateTransform.XProperty));
            Storyboard.SetTarget(moveY, _animatedTranslate);
            Storyboard.SetTargetProperty(moveY, new PropertyPath(TranslateTransform.YProperty));
            storyboard.Children.Add(moveX);
            storyboard.Children.Add(moveY);

            // Опционально: вращение фигуры по касательной к пути.
            if (ChkRotate.IsChecked == true)
            {
                var rotate = new DoubleAnimationUsingPath
                {
                    PathGeometry = geometry,
                    Source = PathAnimationSource.Angle,
                    Duration = TimeSpan.FromSeconds(8)
                };
                Storyboard.SetTarget(rotate, _animatedRotate);
                Storyboard.SetTargetProperty(rotate, new PropertyPath(RotateTransform.AngleProperty));
                storyboard.Children.Add(rotate);
            }

            storyboard.Completed += (s, _) =>
            {
                if (ReferenceEquals(s, _animationStoryboard))
                {
                    _animationStoryboard = null;
                    BtnAnimateRectangle.Content = "Анимировать фигуру (PathAnimation)";
                }
            };

            _animationStoryboard = storyboard;
            storyboard.Begin();
            BtnAnimateRectangle.Content = "Остановить анимацию";
        }
    }
}
