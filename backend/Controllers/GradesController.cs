using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace backend.Controllers;

public record CreateEnrollmentDto
{
    [Required]
    public Guid StudentId { get; set; }
    
    [Required]
    public Guid CourseId { get; set; }
    
    public decimal? Score { get; set; }
    
    public string? Status { get; set; }
    
    public string? SessionType { get; set; }
    
    public string? Comment { get; set; }
    
    public string? Code { get; set; }
}

[ApiController]
[Route("api/[controller]")]
public class GradesController(ApplicationDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Enrollment>>> GetAll()
    {
        var grades = await context.Enrollments
            .OrderByDescending(e => e.UpdatedAt)
            .ToListAsync();

        // MANUALLY LOAD RELATED DATA (Fix for MongoDB provider limitation)
        var studentIds = grades.Select(e => e.StudentId).Distinct().ToList();
        var courseIds = grades.Select(e => e.CourseId).Distinct().ToList();

        var students = await context.Students.Where(s => studentIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id);
        var courses = await context.Courses.Where(c => courseIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id);

        foreach (var grade in grades)
        {
            if (students.TryGetValue(grade.StudentId, out var s)) grade.Student = s;
            if (courses.TryGetValue(grade.CourseId, out var c)) grade.Course = c;
        }

        return Ok(grades);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Enrollment>> Get(Guid id)
    {
        var grade = await context.Enrollments
            .FirstOrDefaultAsync(e => e.Id == id);
            
        if (grade is null) return NotFound();

        // Load related data
        grade.Student = await context.Students.FindAsync(grade.StudentId);
        grade.Course = await context.Courses.FindAsync(grade.CourseId);

        return Ok(grade);
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Enrollment>> Create([FromBody] CreateEnrollmentDto dto)
    {
        // Vérifier manuellement que les champs requis sont présents
        if (dto.StudentId == Guid.Empty || dto.CourseId == Guid.Empty)
        {
            return BadRequest(new { 
                message = "StudentId et CourseId sont requis et doivent être supérieurs à 0",
                errors = new Dictionary<string, string[]>
                {
                    { "StudentId", new[] { "StudentId est requis" } },
                    { "CourseId", new[] { "CourseId est requis" } }
                }
            });
        }

        if (!ModelState.IsValid)
    {
            return BadRequest(ModelState);
        }

        // Créer un nouvel Enrollment avec seulement les IDs (pas les objets de navigation)
        var enrollment = new Enrollment
        {
            StudentId = dto.StudentId,
            CourseId = dto.CourseId,
            Score = dto.Score,
            Status = dto.Status,
            SessionType = dto.SessionType,
            Comment = dto.Comment,
            Code = dto.Code,
            UpdatedAt = DateTime.UtcNow
        };

        context.Enrollments.Add(enrollment);
        await context.SaveChangesAsync();
        
        // Charger l'enrollment avec les objets de navigation pour la réponse
        var created = await context.Enrollments
            .FirstOrDefaultAsync(e => e.Id == enrollment.Id);
        
        if (created != null)
        {
            created.Student = await context.Students.FindAsync(created.StudentId);
            created.Course = await context.Courses.FindAsync(created.CourseId);
        }
            
        return CreatedAtAction(nameof(Get), new { id = enrollment.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Update(Guid id, [FromBody] Enrollment updated)
    {
        var grade = await context.Enrollments.FindAsync(id);
        if (grade is null) return NotFound();

        grade.Code = updated.Code;
        grade.StudentId = updated.StudentId;
        grade.CourseId = updated.CourseId;
        grade.Score = updated.Score;
        grade.Status = updated.Status;
        grade.SessionType = updated.SessionType;
        grade.Comment = updated.Comment;
        grade.UpdatedAt = updated.UpdatedAt ?? DateTime.UtcNow;

        await context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Delete(Guid id)
    {
        var grade = await context.Enrollments.FindAsync(id);
        if (grade is null) return NotFound();

        context.Enrollments.Remove(grade);
        await context.SaveChangesAsync();
        return NoContent();
    }
}

