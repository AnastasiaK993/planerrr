using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Planer.Models;
using Planer.Services;

namespace Planer.Page
{
    public partial class CalendarPage
    {
        private DateTime _currentMonth = DateTime.Today;
        private DateTime _selectedDate = DateTime.Today;
        private Dictionary<DateTime, string> _dayColors = new();

        public CalendarPage()
        {
            InitializeComponent();
            LoadTargetsAndColors();
            DrawCalendar();

            CalendarGrid.MouseDown += (s, e) =>
            {
                if (e.OriginalSource is FrameworkElement fe && fe.Tag is DateTime d)
                {
                    _selectedDate = d;
                    LoadTasksForSelectedDay();
                }
            };

            TasksList.MouseDoubleClick += (s, e) =>
            {
                if (TasksList.SelectedItem is TaskItem t)
                {
                    Session.EditTask = t;
                    NavigationService?.Navigate(new TaskCreatePage());
                }
            };
        }

        private void LoadTargetsAndColors()
        {
            if (Session.CurrentUser == null) return;

            TargetCombo.ItemsSource = DatabaseService.GetTargets(Session.CurrentUser.IdProfile);
            if (TargetCombo.Items.Count > 0) TargetCombo.SelectedIndex = 0;
            if (ColorCombo.Items.Count > 0) ColorCombo.SelectedIndex = 0;

            _dayColors = DatabaseService.GetDayColors(Session.CurrentUser.IdProfile);
        }

        private void DrawCalendar()
        {
            CalendarGrid.Children.Clear();
            MonthTitle.Text = _currentMonth.ToString("MMMM yyyy",
                new CultureInfo("ru-RU")).ToUpper();

            var first = new DateTime(_currentMonth.Year, _currentMonth.Month, 1);
            int offset = ((int)first.DayOfWeek + 6) % 7;
            int daysInMonth = DateTime.DaysInMonth(_currentMonth.Year, _currentMonth.Month);

            for (int i = 0; i < 42; i++)
            {
                int dayNum = i - offset + 1;
                if (dayNum < 1 || dayNum > daysInMonth)
                {
                    CalendarGrid.Children.Add(new Border
                    {
                        BorderBrush = new SolidColorBrush(Color.FromRgb(200, 180, 160)),
                        BorderThickness = new Thickness(0.5),
                        Background = new SolidColorBrush(Color.FromRgb(250, 245, 235))
                    });
                    continue;
                }

                var day = new DateTime(_currentMonth.Year, _currentMonth.Month, dayNum);
                bool isWeekend = day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday;
                bool isToday = day.Date == DateTime.Today;
                bool isSelected = day.Date == _selectedDate;

                Brush bg = Brushes.White;
                if (_dayColors.TryGetValue(day.Date, out var colorStr))
                {
                    try
                    {
                        bg = (Brush)new BrushConverter().ConvertFromString(colorStr);
                    }
                    catch { bg = Brushes.White; }
                }
                else if (isToday)
                {
                    bg = new SolidColorBrush(Color.FromRgb(255, 230, 200));
                }

                var border = new Border
                {
                    BorderBrush = isSelected
                        ? Brushes.Black
                        : new SolidColorBrush(Color.FromRgb(60, 40, 20)),
                    BorderThickness = new Thickness(isSelected ? 2 : 1),
                    Background = bg,
                    Tag = day,
                    Cursor = Cursors.Hand
                };

                var txt = new TextBlock
                {
                    Text = dayNum.ToString(),
                    FontSize = 18,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(8),
                    Foreground = isWeekend
                        ? new SolidColorBrush(Color.FromRgb(180, 60, 60))
                        : Brushes.Black
                };

                border.Child = txt;
                CalendarGrid.Children.Add(border);
            }
        }

        private void LoadTasksForSelectedDay()
        {
            SelectedDateText.Text = "Задачи на " + _selectedDate.ToString("dd.MM.yyyy");

            if (Session.CurrentUser == null) return;
            TasksList.ItemsSource = DatabaseService.GetTasksForDay(
                _selectedDate, Session.CurrentUser.IdProfile);

            DrawCalendar(); 
        }

        private void PaintDay_Click(object sender, RoutedEventArgs e)
        {
            if (Session.CurrentUser == null)
                return;
            if (TargetCombo.SelectedItem == null)
                return;
            if (ColorCombo.SelectedItem == null) 
                return;

            Target t = (Target)TargetCombo.SelectedItem;
            ComboBoxItem ci = (ComboBoxItem)ColorCombo.SelectedItem;
            string color = ci.Tag == null ? "" : ci.Tag.ToString();

            if (color == "")
                DatabaseService.RemoveTargetDayColor(t.IdTarget, _selectedDate);
            else
                DatabaseService.SetTargetDayColor(t.IdTarget, _selectedDate, color);

            _dayColors = DatabaseService.GetDayColors(Session.CurrentUser.IdProfile);
            DrawCalendar();
        }

        private void PrevMonth_Click(object sender, RoutedEventArgs e)
        {
            _currentMonth = _currentMonth.AddMonths(-1);
            DrawCalendar();
        }

        private void NextMonth_Click(object sender, RoutedEventArgs e)
        {
            _currentMonth = _currentMonth.AddMonths(1);
            DrawCalendar();
        }

        private void CreateTask_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new TaskCreatePage());
        }

        private void ColorCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}