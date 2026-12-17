using System;
using System.Windows;
using System.Windows.Controls;
using Planer.Services;

namespace Planer.Page
{
    public partial class SubTaskCreatePage
    {
        public SubTaskCreatePage()
        {
            InitializeComponent();

            StartDate.SelectedDate = DateTime.Today;
            EndDate.SelectedDate = DateTime.Today;

            if (Session.EditSubTask != null)
            {
                SaveButton.Content = "Изменить";
                var s = Session.EditSubTask;
                TextBox.Text = s.Text;
                StartDate.SelectedDate = s.StartDate;
                EndDate.SelectedDate = s.EndDate;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TextBox.Text))
            { Msg.Text = "Введи название подзадачи"; return; }

            if (StartDate.SelectedDate == null || EndDate.SelectedDate == null)
            { Msg.Text = "Выбери даты"; return; }

            if (EndDate.SelectedDate < StartDate.SelectedDate)
            { Msg.Text = "Конец не может быть раньше начала"; return; }

            if (Session.EditSubTask != null)
            {
                
                DatabaseService.UpdateSubTask(Session.EditSubTask.IdSubtask,
                    TextBox.Text, StartDate.SelectedDate.Value, EndDate.SelectedDate.Value);
                Session.EditSubTask = null;
                NavigationService?.GoBack();
                return;
            }

            NavigationService?.GoBack();
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            Session.EditSubTask = null;
            NavigationService?.GoBack();
        }
    }
}