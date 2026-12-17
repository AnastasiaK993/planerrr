using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Planer.Models;
using Planer.Services;

namespace Planer.Page
{
    public partial class TargetPage
    {
        public TargetPage()
        {
            InitializeComponent();
            LoadTargets();
        }
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded) return;
            LoadTargets();
        }
        private void LoadTargets()
        {
            var targets = DatabaseService.GetTargets(Session.CurrentUser.IdProfile);

            string q = SearchBox.Text.Trim().ToLower();
            if (!string.IsNullOrWhiteSpace(q))
                targets = targets.FindAll(t => (t.Text ?? "").ToLower().Contains(q));
            TargetsPanel.Children.Clear();

            if (Session.CurrentUser == null) return;

            

            foreach (var t in targets)
            {
                int percent = DatabaseService.GetTargetProgress(t.IdTarget);

                var panel = new StackPanel
                {
                    Margin = new Thickness(10, 0, 25, 0),
                    Cursor = Cursors.Hand,
                    Tag = t
                };

                var ring = CreateProgressRing(percent);

                var title = new TextBlock
                {
                    Text = t.Text ?? "Без названия",
                    FontSize = 14,
                    TextAlignment = TextAlignment.Center,
                    MaxWidth = 110,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 6, 0, 0)
                };

                panel.Children.Add(ring);
                panel.Children.Add(title);

                var check = new CheckBox
                {
                    IsChecked = t.Status,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 0),
                    Tag = t
                };
                check.Click += (s, e) =>
                {
                    var tt = (Target)((CheckBox)s).Tag;
                    tt.Status = !tt.Status;
                    DatabaseService.UpdateTargetStatus(tt.IdTarget, tt.Status);
                };
                panel.Children.Add(check);

                panel.MouseLeftButtonUp += (s, e) =>
                {
                    if (e.ClickCount == 1 && s is FrameworkElement fe && fe.Tag is Target tt)
                        LoadTasksForTarget(tt);
                };

                panel.MouseLeftButtonDown += (s, e) =>
                {
                    if (e.ClickCount == 2 && s is FrameworkElement fe && fe.Tag is Target tt)
                    {
                        Session.EditTarget = tt;
                        NavigationService?.Navigate(new TargetCreatePage());
                    }
                };

                TargetsPanel.Children.Add(panel);
            }
        }

        private Grid CreateProgressRing(int percent)
        {
            var grid = new Grid { Width = 120, Height = 120 };

            var bg = new Ellipse
            {
                Width = 120,
                Height = 120,
                Stroke = new SolidColorBrush(Color.FromRgb(220, 220, 220)),
                StrokeThickness = 14
            };

            double sweep = 360.0 * percent / 100.0;
            var arcColor = percent >= 90 ? Color.FromRgb(120, 200, 80) :
                           percent >= 70 ? Color.FromRgb(250, 190, 30) :
                           Color.FromRgb(230, 50, 50);

            var arc = new Path
            {
                Stroke = new SolidColorBrush(arcColor),
                StrokeThickness = 14,
                Data = CreateArcGeometry(60, 60, 53, 53, sweep)
            };

            var txt = new TextBlock
            {
                Text = percent + "%",
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(arcColor),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            grid.Children.Add(bg);
            grid.Children.Add(arc);
            grid.Children.Add(txt);

            return grid;
        }

        private static Geometry CreateArcGeometry(double cx, double cy,
            double rx, double ry, double angle)
        {
            double a = angle * Math.PI / 180.0;
            double x1 = cx + rx * Math.Sin(0);
            double y1 = cy - ry;
            double x2 = cx + rx * Math.Sin(a);
            double y2 = cy - ry * Math.Cos(a);
            bool largeArc = angle > 180.0;

            var figure = new PathFigure
            {
                StartPoint = new Point(x1, y1),
                IsClosed = false
            };
            figure.Segments.Add(new ArcSegment(
                new Point(x2, y2),
                new Size(rx, ry),
                0,
                largeArc,
                SweepDirection.Clockwise,
                true));

            var geo = new PathGeometry();
            geo.Figures.Add(figure);
            return geo;
        }

        private void LoadTasksForTarget(Target t)
        {
            SelectedTargetText.Text = "Задачи по цели: " + (t.Text ?? "");
            TasksList.ItemsSource = DatabaseService.GetTasksByTarget(t.IdTarget);
        }

        private void CreateTarget_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new TargetCreatePage());
        }
    }
}