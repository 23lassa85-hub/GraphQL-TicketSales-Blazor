using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GraphQL.DataAccess.Entity
{
    public class Ticket
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int TrainId { get; set; }

        public Train Train { get; set; } = null!;

        public int CarriageId { get; set; }

        public Carriage Carriage { get; set; } = null!;

        public int SeatNumber { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }

        public int? PassengerId { get; set; }

        public Passenger? Passenger { get; set; }

        public int? SellerId { get; set; }

        public Seller? Seller { get; set; }

        public DateTime? SoldAt { get; set; }

        [NotMapped]
        public bool IsSold => PassengerId.HasValue;
    }
}
