using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController(ApplicationDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Course>>> GetAll()
    {
        // 1. Récupérer les cours
        var courses = await context.Courses
            .OrderBy(c => c.Title)
            .ToListAsync();

        // 2. Récupérer les IDs des enseignants
        var teacherIds = courses
            .Where(c => c.TeacherId.HasValue)
            .Select(c => c.TeacherId!.Value)
            .Distinct()
            .ToList();

        // 3. Charger les enseignants correspondants
        var teachers = await context.Teachers
            .Where(t => teacherIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id);

        // 4. Associer manuellement
        foreach (var course in courses)
        {
            if (course.TeacherId.HasValue && teachers.TryGetValue(course.TeacherId.Value, out var teacher))
            {
                course.Teacher = teacher;
            }
        }

        return Ok(courses);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Course>> Get(Guid id)
    {
        var course = await context.Courses
            .FirstOrDefaultAsync(c => c.Id == id);
            
        if (course is null) return NotFound();

        // Charger manuellement l'enseignant si nécessaire
        if (course.TeacherId.HasValue)
        {
            course.Teacher = await context.Teachers.FindAsync(course.TeacherId.Value);
        }

        return Ok(course);
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Course>> Create([FromBody] Course course)
    {
        context.Courses.Add(course);
        await context.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = course.Id }, course);
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Update(Guid id, [FromBody] Course updated)
    {
        var course = await context.Courses.FindAsync(id);
        if (course is null) return NotFound();

        course.Code = updated.Code;
        course.Title = updated.Title;
        course.Description = updated.Description;
        course.Department = updated.Department;
        course.Level = updated.Level;
        course.Hours = updated.Hours;
        course.Schedule = updated.Schedule;
        course.Status = updated.Status;
        course.TeacherId = updated.TeacherId;

        await context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Delete(Guid id)
    {
        var course = await context.Courses.FindAsync(id);
        if (course is null) return NotFound();

        context.Courses.Remove(course);
        await context.SaveChangesAsync();
        return NoContent();
    }
}

