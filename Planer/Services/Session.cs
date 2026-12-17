using Planer.Models;
namespace Planer.Services
{
    public static class Session
    {
        public static UserProfile? CurrentUser;
        public static Persona? CurrentPersona;
        public static Target? EditTarget;
        public static TaskItem? EditTask;
        public static SubTask? EditSubTask;
    }
}