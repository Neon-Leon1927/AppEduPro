using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;

namespace AppEduPro.Models
{
    public class Course
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Direction { get; set; } = string.Empty;
        public int Duration { get; set; }
        public DateTime StartDate { get; set; }
        public decimal Price { get; set; }
        public string TeacherType { get; set; } = string.Empty;
        public int GroupCapacity { get; set; }
        public int FreeSlots { get; set; }
        public string ImageFileName { get; set; }
        public string ImagePath
        {
            get
            {
                if (!string.IsNullOrEmpty(ImageFileName))
                {
                    return $"/Images/{ImageFileName}";
                }
                return "/Images/default_course.png";
            }
        }

        // Свойства для подсветки
        public bool IsStartingSoon => (StartDate - DateTime.Now).TotalDays < 7;
        public bool IsFewSeats => GroupCapacity > 0 && (FreeSlots * 100.0 / GroupCapacity) < 10;
        public bool HasDiscount { get; set; }
    }
}
