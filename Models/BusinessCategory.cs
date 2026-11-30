using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Universal_server.Models
{
    public class BusinessCategory
    {
        [Key]
        public int BusinessCategoryId { get; set; }

        public Business? Business { get; set; }
        [ForeignKey(nameof(Business))]
        public int? BusinessId { get; set; }

        public Category? Category { get; set; }
        [ForeignKey(nameof(Category))]
        public int? CategoryId { get; set; }
    }
}
