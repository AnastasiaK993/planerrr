using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Planer.Models;
using Planer.Services;

namespace Planer.Page
{
    public partial class TaskPage
    {
        public TaskPage()
        {
            InitializeComponent();

            PriorityFilter.Items.Clear();
            PriorityFilter.Items.Add(new ComboBoxItem { Content = "Все приоритеты", Tag = 0 });

            if (Session.CurrentUser != null)
            {
                var prs = DatabaseService.GetPriorities();
                foreach (var p in prs)
                    PriorityFilter.Items.Add(new ComboBoxItem
                    {
                        Content = p.NamePriority,
                        Tag = p.IdPriority
                    });
            }

            PriorityFilter.SelectedIndex = 0;
            LoadTasks();
        }
        private void PriorityFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            LoadTasks();
        }
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded) return;
            LoadTasks();
        }
        private void LoadTasks()
        {
          
            TasksPanel.Children.Clear();
            if (Session.CurrentUser == null) return;

            var tasks = DatabaseService.GetAllTasks(Session.CurrentUser.IdProfile);

            int filter = 0;
            if (PriorityFilter?.SelectedItem is ComboBoxItem ci && ci.Tag is int id)
                filter = id;

            if (filter > 0)
                tasks = tasks.Where(t => t.IdPriority == filter).ToList();

            foreach (var task in tasks)
                TasksPanel.Children.Add(CreateTaskRow(task));
            
            string q = SearchBox.Text.Trim().ToLower();
            if (!string.IsNullOrWhiteSpace(q))
                tasks = tasks.Where(t => (t.Text ?? "").ToLower().Contains(q)).ToList();

        }

        private FrameworkElement CreateTaskRow(TaskItem task)
        {
            var wrapper = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };

            bool overdue = task.EndDate.HasValue
                           && task.EndDate.Value.Date < DateTime.Today
                           && !task.Status;

            var row = new Border
            {
                Background = overdue
                    ? new SolidColorBrush(Color.FromRgb(255, 220, 220))
                    : Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(180, 160, 140)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8),
                Cursor = Cursors.Hand,
                Tag = task
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var title = new TextBlock
            {
                Text = task.Text ?? "Без названия",
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                TextDecorations = task.Status ? TextDecorations.Strikethrough : null,
                Foreground = overdue
                    ? Brushes.DarkRed
                    : (task.Status ? Brushes.Gray : Brushes.Black)
            };
            grid.Children.Add(title);

            if (task.IdTarget > 0)
            {
                var goalName = DatabaseService.GetTargetName(task.IdTarget);
                if (!string.IsNullOrWhiteSpace(goalName))
                {
                    var goal = new TextBlock
                    {
                        Text = " • " + goalName,
                        FontSize = 12,
                        Foreground = Brushes.Gray,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(8, 0, 0, 0)
                    };
                    Grid.SetColumn(goal, 0);
                    goal.HorizontalAlignment = HorizontalAlignment.Center;
                    grid.Children.Add(goal);
                }
            }

            var dates = new TextBlock
            {
                FontSize = 12,
                Foreground = Brushes.Gray,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 10, 0)
            };
            if (task.StartDate.HasValue || task.EndDate.HasValue)
            {
                var s = task.StartDate?.ToString("dd.MM") ?? "…";
                var e = task.EndDate?.ToString("dd.MM") ?? "…";
                dates.Text = s + " — " + e;
            }
            Grid.SetColumn(dates, 1);
            grid.Children.Add(dates);

            var check = new CheckBox
            {
                IsChecked = task.Status,
                VerticalAlignment = VerticalAlignment.Center,
                Tag = task
            };
            check.Click += (s, e) =>
            {
                var t = (TaskItem)((CheckBox)s).Tag;
                t.Status = !t.Status;
                DatabaseService.CloseTaskWithSubTasks(t.IdTask,
                    Session.CurrentUser?.IdProfile ?? 0, t.Status);
                LoadTasks();
            };
            Grid.SetColumn(check, 2);
            grid.Children.Add(check);

            row.Child = grid;
            wrapper.Children.Add(row);

            var subPanel = new StackPanel { Margin = new Thickness(25, 4, 0, 0) };

            row.MouseLeftButtonUp += (s, e) =>//1
            {
                if (e.ClickCount != 1 || e.OriginalSource is CheckBox) return;

                if (subPanel.Children.Count > 0)
                {
                    subPanel.Children.Clear();
                    return;
                }

                var subs = DatabaseService.GetSubTasks(task.IdTask);
                if (subs.Count == 0)
                {
                    subPanel.Children.Add(new TextBlock
                    {
                        Text = "Подзадач нет",
                        FontSize = 12,
                        Foreground = Brushes.Gray,
                        Margin = new Thickness(4)
                    });
                }
                else
                {
                    foreach (var st in subs)
                        subPanel.Children.Add(CreateSubTaskRow(st));
                }
            };

            row.MouseLeftButtonDown += (s, e) =>//2
            {
                if (e.ClickCount == 2 && e.OriginalSource is not CheckBox)
                {
                    Session.EditTask = task;
                    NavigationService?.Navigate(new TaskCreatePage());
                }
            };

            wrapper.Children.Add(subPanel);
            return wrapper;
        }

        private FrameworkElement CreateSubTaskRow(SubTask st)
        {
            var grid = new Grid
            {
                Margin = new Thickness(0, 2, 0, 2),
                Background = Brushes.Transparent
            };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var title = new TextBlock
            {
                Text = "— " + (st.Text ?? "Без названия"),
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                TextDecorations = st.Status ? TextDecorations.Strikethrough : null,
                Foreground = st.Status ? Brushes.Gray : Brushes.Black
            };
            grid.Children.Add(title);

            var exp = new TextBlock
            {
                Text = "+" + Math.Round(st.Experience) + " оп.",
                FontSize = 11,
                Foreground = Brushes.Gray,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 10, 0)
            };
            Grid.SetColumn(exp, 1);
            grid.Children.Add(exp);

            var check = new CheckBox
            {
                IsChecked = st.Status,
                VerticalAlignment = VerticalAlignment.Center,
                Tag = st
            };
            check.Click += (s, e) =>
            {
                var item = (SubTask)((CheckBox)s).Tag;
                item.Status = !item.Status;
                DatabaseService.UpdateSubTaskStatus(item.IdSubtask, item.Status,
                    Session.CurrentUser?.IdProfile ?? 0);
                LoadTasks();
            };
            Grid.SetColumn(check, 2);
            grid.Children.Add(check);

            grid.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2 && e.OriginalSource is not CheckBox)
                {
                    Session.EditSubTask = st;
                    NavigationService?.Navigate(new SubTaskCreatePage());
                }
            };

            return grid;
        }

        private void CreateTask_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new TaskCreatePage());
        }

    }
}