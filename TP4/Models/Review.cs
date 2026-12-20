using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TP4.Models;

public class Review
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }

    [Range(1, 5, ErrorMessage = "La note doit être comprise entre 1 et 5.")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Le commentaire est obligatoire.")]
    [StringLength(1000, ErrorMessage = "Le commentaire ne peut pas dépasser 1000 caractères.")]
    public string Comment { get; set; } = string.Empty;

    public List<string> Tags { get; set; } = new();
    public bool Spoiler { get; set; }

    [Required(ErrorMessage = "La langue est obligatoire.")]
    [StringLength(10)]
    public string Language { get; set; } = "fr";
}
