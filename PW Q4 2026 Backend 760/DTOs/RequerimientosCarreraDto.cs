using System.ComponentModel.DataAnnotations;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.DTOs;

    public class SetRequerimientosCarreraDto
    {
        [Required(ErrorMessage = "Colocar la carrera es obligatorio")]
        [StringLength(120, MinimumLength = 2)]
        public string Career { get; set; } = string.Empty;

        [Range(1, 5000, ErrorMessage = "Las horas requeridas deben estar entre 1 y 5000. No pueden ser menores a 0")]
        public double RequiredHours { get; set; }
    }
    public class RequerimientosCarreraDto
    {
        public string Id { get; set; } = string.Empty;
        public string Career { get; set; } = string.Empty;
        public double RequiredHours { get; set; }
        public DateTime UpdatedAt { get; set; }

        public static RequerimientosCarreraDto From(RequerimientosCarrera c) => new()
        {
            Id = c.Id,
            Career = c.Career,
            RequiredHours = c.RequiredHours,
            UpdatedAt = c.UpdatedAt
        };
    }

