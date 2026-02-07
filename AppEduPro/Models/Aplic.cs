using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AppEduPro.Models
{
    public class Aplic
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public int ClientId { get; set; }
        public DateTime AplicDate { get; set; }
        public string Status { get; set; } = "Новая";
        public int SeatsCount { get; set; }
        public decimal TotalPrice { get; set; }
        public string Comment { get; set; }

        // Дополнительные свойства для отображения
        public string ClientName { get; set; }
        public string CourseName { get; set; }
    }
}
