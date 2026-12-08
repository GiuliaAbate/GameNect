using System.ComponentModel.DataAnnotations;

namespace GameNect.Api.DTOs.Posts;

public class CreatePostRequest
{
    [Required] [StringLength(2000)] public string Content { get; set; } = null!;
}