using System;
using System.ComponentModel.DataAnnotations;

namespace SportsSite.Entity
{
    public class ShipEngineLog
    {
        [Key]
        public int Id { get; set; }
        
        public int OrderId { get; set; }
        
        public string? RequestJson { get; set; }
        
        public string? ResponseJson { get; set; }
        
        public string? ErrorMessage { get; set; }
        
        public DateTime CreatedAt { get; set; }
    }
}

