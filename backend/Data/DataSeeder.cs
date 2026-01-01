using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Data;

public class DataSeeder(ApplicationDbContext context, IConfiguration configuration, ILogger<DataSeeder> logger)
{
    public async Task SeedAsync()
    {
        // MongoDB doesn't rely on migrations in the same way, but ensuring created is good practice
        // context.Database.MigrateAsync() is for relational migrations.
        // We can just proceed to seed.
        
        // 1. SEED TEACHERS
        Teacher? lastTeacher = null;
        
        if (!await context.Teachers.AnyAsync())
        {
            var seedTeachers = new List<Teacher>
            {
                new Teacher { Id = Guid.NewGuid(), Code = "TCH-001", FirstName = "Ahmed", LastName = "Benali", Email = "ahmed.benali@school.com", Status = "Actif", Subject = "Réseaux", Seniority = "8 ans", Hours = "20h", Phone = "+212 6 12 34 56 78", Department = "Informatique" },
                new Teacher { Id = Guid.NewGuid(), Code = "TCH-002", FirstName = "Fatima", LastName = "Alaoui", Email = "fatima.alaoui@school.com", Status = "Actif", Subject = "Développement web", Seniority = "6 ans", Hours = "18h", Phone = "+212 6 23 45 67 89", Department = "Informatique" },
                new Teacher { Id = Guid.NewGuid(), Code = "TCH-003", FirstName = "Mohamed", LastName = "Idrissi", Email = "mohamed.idrissi@school.com", Status = "Disponible", Subject = "Systèmes embarqués", Seniority = "10 ans", Hours = "22h", Phone = "+212 6 34 56 78 90", Department = "Informatique" },
                new Teacher { Id = Guid.NewGuid(), Code = "TCH-004", FirstName = "Aicha", LastName = "Tazi", Email = "aicha.tazi@school.com", Status = "Actif", Subject = "Cybersécurité", Seniority = "7 ans", Hours = "16h", Phone = "+212 6 45 67 89 01", Department = "Informatique" },
                new Teacher { Id = Guid.NewGuid(), Code = "TCH-005", FirstName = "Youssef", LastName = "Bennani", Email = "youssef.bennani@school.com", Status = "Actif", Subject = "Data science", Seniority = "5 ans", Hours = "20h", Phone = "+212 6 56 78 90 12", Department = "Informatique" },
                new Teacher { Id = Guid.NewGuid(), Code = "TCH-006", FirstName = "Sanae", LastName = "El Amrani", Email = "sanae.elamrani@school.com", Status = "Actif", Subject = "Intelligence artificielle", Seniority = "9 ans", Hours = "18h", Phone = "+212 6 67 89 01 23", Department = "Informatique" },
                new Teacher { Id = Guid.NewGuid(), Code = "TCH-007", FirstName = "Karim", LastName = "Chraibi", Email = "karim.chraibi@school.com", Status = "Disponible", Subject = "Cloud & DevOps", Seniority = "4 ans", Hours = "20h", Phone = "+212 6 78 90 12 34", Department = "Informatique" },
                new Teacher { Id = Guid.NewGuid(), Code = "TCH-008", FirstName = "Nadia", LastName = "Fassi", Email = "nadia.fassi@school.com", Status = "Actif", Subject = "Bases de données", Seniority = "11 ans", Hours = "16h", Phone = "+212 6 89 01 23 45", Department = "Informatique" },
                new Teacher { Id = Guid.NewGuid(), Code = "TCH-009", FirstName = "Omar", LastName = "Berrada", Email = "omar.berrada@school.com", Status = "Actif", Subject = "Algorithmique", Seniority = "12 ans", Hours = "22h", Phone = "+212 6 90 12 34 56", Department = "Informatique" },
                new Teacher { Id = Guid.NewGuid(), Code = "TCH-010", FirstName = "Yassine", LastName = "Bakkali", Email = "yassine.bakkali@school.com", Status = "Actif", Subject = "Innovation IT", Seniority = "3 ans", Hours = "15h", Phone = "+212 6 01 23 45 67", Department = "Informatique" }
            };
            context.Teachers.AddRange(seedTeachers);
            logger.LogInformation("10 enseignants ajoutés (Base vide).");
            await context.SaveChangesAsync();
        }
        else if (!await context.Teachers.AnyAsync(t => t.Code == "TCH-010"))
        {
             // Base not empty but TCH-010 missing, add him
             context.Teachers.Add(new Teacher { Id = Guid.NewGuid(), Code = "TCH-010", FirstName = "Yassine", LastName = "Bakkali", Email = "yassine.bakkali@school.com", Status = "Actif", Subject = "Innovation IT", Seniority = "3 ans", Hours = "15h", Phone = "+212 6 01 23 45 67", Department = "Informatique" });
             logger.LogInformation("Enseignant TCH-010 ajouté (ajout incrémental).");
             await context.SaveChangesAsync();
        }
        // CLEANUP DUPLICATES (User reported 11 teachers instead of 10)
        var yassines = await context.Teachers.Where(t => t.LastName == "Bakkali" && t.FirstName == "Yassine").ToListAsync();
        if (yassines.Count > 1)
        {
            // Keep the one with the correct Code "TCH-010", or the first one if both match
            var valid = yassines.FirstOrDefault(t => t.Code == "TCH-010") ?? yassines.First();
            foreach (var y in yassines)
            {
                if (y.Id != valid.Id)
                {
                    context.Teachers.Remove(y);
                }
            }
            await context.SaveChangesAsync();
            logger.LogInformation($"Doublons de Yassine Bakkali supprimés. Reste : {valid.Id}");
        }

       // Get the teacher for course assignment
        // Get the teacher for course assignment
        lastTeacher = await context.Teachers.FirstOrDefaultAsync(t => t.Code == "TCH-010") 
                      ?? await context.Teachers.OrderBy(t => t.Email).LastOrDefaultAsync();

        // 2. SEED COURSES
        // 2. SEED COURSES (RECREATE)
        // Récupérer les 10 premiers enseignants
        var teachers = await context.Teachers.OrderBy(t => t.Code).Take(10).ToListAsync();
        
        // Supprimer TOUS les cours existants pour recréer proprement
        var existingCourses = await context.Courses.ToListAsync();
        if (existingCourses.Any())
        {
            context.Courses.RemoveRange(existingCourses);
            await context.SaveChangesAsync();
            logger.LogInformation("Tous les anciens cours ont été supprimés.");
        }

        // Créer les 10 nouveaux cours
        var newCourses = new List<Course>();
        var subjects = new[] { "Réseaux Avancés", "Développement Mobile", "Systèmes Distribués", "Audit Sécurité", "Big Data", "Machine Learning", "Cloud Computing", "NoSQL", "Complexité Algo", "Architecture Microservices" };

        for (int i = 0; i < 10; i++)
        {
            // Sécuriser si moins de 10 profs
            var teacher = teachers.Any() ? teachers[i % teachers.Count] : null;
            var subject = (i < subjects.Length) ? subjects[i] : $"Sujet {i+1}";

            newCourses.Add(new Course 
            { 
                Id = Guid.NewGuid(), 
                Code = $"CRS-2025-{i+1:00}", 
                Title = subject, 
                Status = "Ouvert", 
                Level = "4IIR", 
                Description = teacher != null 
                    ? $"Cours dispensé par {teacher.FirstName} {teacher.LastName}" 
                    : "Enseignant à définir",
                Schedule = $"Lundi {8+i}h-{(10+i)}h",
                Department = teacher?.Department ?? "Informatique",
                Hours = "30h",
                Teacher = teacher,

                TeacherId = teacher?.Id
            });

            // SYNC SPECIALTY (User Request): Update teacher subject to match the course they teach
            if (teacher != null)
            {
                teacher.Subject = subject;
            }
        }
        
        context.Courses.AddRange(newCourses);
        await context.SaveChangesAsync();
        logger.LogInformation("10 nouveaux cours créés et assignés aux enseignants.");

        // 3. SEED STUDENTS
        if (!await context.Students.AnyAsync())
        {
            var seedStudents = new[]
            {
                new Student { Id = Guid.NewGuid(), Code = "STU-001", FirstName = "Youssef", LastName = "Alami", Email = "youssef.alami@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "1IIR", Status = "Actif", Average = 15.5m, UpdatedAt = DateTime.UtcNow.AddDays(-5) },
                new Student { Id = Guid.NewGuid(), Code = "STU-002", FirstName = "Sara", LastName = "Bennani", Email = "sara.bennani@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "1IIR", Status = "Actif", Average = 16.2m, UpdatedAt = DateTime.UtcNow.AddDays(-3) },
                new Student { Id = Guid.NewGuid(), Code = "STU-003", FirstName = "Mehdi", LastName = "Chraibi", Email = "mehdi.chraibi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "1IIR", Status = "En attente", Average = 12.8m, UpdatedAt = DateTime.UtcNow.AddDays(-10) },
                new Student { Id = Guid.NewGuid(), Code = "STU-004", FirstName = "Amina", LastName = "El Fassi", Email = "amina.elfassi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "2IIR", Status = "Actif", Average = 17.5m, UpdatedAt = DateTime.UtcNow.AddDays(-2) },
                new Student { Id = Guid.NewGuid(), Code = "STU-005", FirstName = "Omar", LastName = "Idrissi", Email = "omar.idrissi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "2IIR", Status = "Actif", Average = 14.3m, UpdatedAt = DateTime.UtcNow.AddDays(-7) },
                new Student { Id = Guid.NewGuid(), Code = "STU-006", FirstName = "Fatima", LastName = "Alaoui", Email = "fatima.alaoui@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "2IIR", Status = "Actif", Average = 18.1m, UpdatedAt = DateTime.UtcNow.AddDays(-1) },
                new Student { Id = Guid.NewGuid(), Code = "STU-007", FirstName = "Karim", LastName = "Tazi", Email = "karim.tazi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "2IIR", Status = "Suspendu", Average = 9.5m, UpdatedAt = DateTime.UtcNow.AddDays(-15) },
                new Student { Id = Guid.NewGuid(), Code = "STU-008", FirstName = "Nadia", LastName = "Berrada", Email = "nadia.berrada@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "3IIR", Status = "Actif", Average = 16.8m, UpdatedAt = DateTime.UtcNow.AddDays(-4) },
                new Student { Id = Guid.NewGuid(), Code = "STU-009", FirstName = "Hassan", LastName = "Benali", Email = "hassan.benali@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "3IIR", Status = "Actif", Average = 15.0m, UpdatedAt = DateTime.UtcNow.AddDays(-6) },
                new Student { Id = Guid.NewGuid(), Code = "STU-010", FirstName = "Laila", LastName = "El Amrani", Email = "laila.elamrani@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "3IIR", Status = "Actif", Average = 17.9m, UpdatedAt = DateTime.UtcNow.AddDays(-2) },
                new Student { Id = Guid.NewGuid(), Code = "STU-011", FirstName = "Rachid", LastName = "Bennani", Email = "rachid.bennani@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "3IIR", Status = "En attente", Average = 13.2m, UpdatedAt = DateTime.UtcNow.AddDays(-12) },
                new Student { Id = Guid.NewGuid(), Code = "STU-012", FirstName = "Salma", LastName = "Chraibi", Email = "salma.chraibi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "3IIR", Status = "Actif", Average = 16.5m, UpdatedAt = DateTime.UtcNow.AddDays(-3) },
                new Student { Id = Guid.NewGuid(), Code = "STU-013", FirstName = "Amine", LastName = "Idrissi", Email = "amine.idrissi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "4IIR", Status = "Actif", Average = 18.5m, UpdatedAt = DateTime.UtcNow.AddDays(-1) },
                new Student { Id = Guid.NewGuid(), Code = "STU-014", FirstName = "Imane", LastName = "Tazi", Email = "imane.tazi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "4IIR", Status = "Actif", Average = 17.2m, UpdatedAt = DateTime.UtcNow.AddDays(-5) },
                new Student { Id = Guid.NewGuid(), Code = "STU-015", FirstName = "Bilal", LastName = "Alami", Email = "bilal.alami@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "4IIR", Status = "Actif", Average = 15.8m, UpdatedAt = DateTime.UtcNow.AddDays(-8) },
                new Student { Id = Guid.NewGuid(), Code = "STU-016", FirstName = "Zineb", LastName = "El Fassi", Email = "zineb.elfassi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "4IIR", Status = "En attente", Average = 11.5m, UpdatedAt = DateTime.UtcNow.AddDays(-20) },
                new Student { Id = Guid.NewGuid(), Code = "STU-017", FirstName = "Anass", LastName = "Berrada", Email = "anass.berrada@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "4IIR", Status = "Actif", Average = 16.3m, UpdatedAt = DateTime.UtcNow.AddDays(-4) },
                new Student { Id = Guid.NewGuid(), Code = "STU-018", FirstName = "Houda", LastName = "Benali", Email = "houda.benali@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "4IIR", Status = "Actif", Average = 14.7m, UpdatedAt = DateTime.UtcNow.AddDays(-6) },
                new Student { Id = Guid.NewGuid(), Code = "STU-019", FirstName = "Yassine", LastName = "Alaoui", Email = "yassine.alaoui@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "5IIR", Status = "Actif", Average = 18.8m, UpdatedAt = DateTime.UtcNow.AddDays(-2) },
                new Student { Id = Guid.NewGuid(), Code = "STU-020", FirstName = "Sanae", LastName = "El Amrani", Email = "sanae.elamrani@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "5IIR", Status = "Actif", Average = 17.6m, UpdatedAt = DateTime.UtcNow.AddDays(-3) },
                new Student { Id = Guid.NewGuid(), Code = "STU-021", FirstName = "Reda", LastName = "Bennani", Email = "reda.bennani@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "5IIR", Status = "Actif", Average = 16.0m, UpdatedAt = DateTime.UtcNow.AddDays(-7) },
                new Student { Id = Guid.NewGuid(), Code = "STU-022", FirstName = "Khadija", LastName = "Chraibi", Email = "khadija.chraibi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "5IIR", Status = "Actif", Average = 19.2m, UpdatedAt = DateTime.UtcNow.AddDays(-1) },
                new Student { Id = Guid.NewGuid(), Code = "STU-023", FirstName = "Tarik", LastName = "Idrissi", Email = "tarik.idrissi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "5IIR", Status = "Actif", Average = 15.4m, UpdatedAt = DateTime.UtcNow.AddDays(-5) },
                new Student { Id = Guid.NewGuid(), Code = "STU-024", FirstName = "Meriem", LastName = "Tazi", Email = "meriem.tazi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "5IIR", Status = "Suspendu", Average = 8.9m, UpdatedAt = DateTime.UtcNow.AddDays(-30) },
                new Student { Id = Guid.NewGuid(), Code = "STU-025", FirstName = "Hamza", LastName = "Alami", Email = "hamza.alami@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "1IIR", Status = "Actif", Average = 13.8m, UpdatedAt = DateTime.UtcNow.AddDays(-9) },
                new Student { Id = Guid.NewGuid(), Code = "STU-026", FirstName = "Aicha", LastName = "El Fassi", Email = "aicha.elfassi@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "1IIR", Status = "Actif", Average = 16.7m, UpdatedAt = DateTime.UtcNow.AddDays(-4) },
                new Student { Id = Guid.NewGuid(), Code = "STU-027", FirstName = "Mohamed", LastName = "Berrada", Email = "mohamed.berrada@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "2IIR", Status = "En attente", Average = 10.5m, UpdatedAt = DateTime.UtcNow.AddDays(-18) },
                new Student { Id = Guid.NewGuid(), Code = "STU-028", FirstName = "Nour", LastName = "Benali", Email = "nour.benali@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "3IIR", Status = "Actif", Average = 17.3m, UpdatedAt = DateTime.UtcNow.AddDays(-2) },
                new Student { Id = Guid.NewGuid(), Code = "STU-029", FirstName = "Adil", LastName = "Alaoui", Email = "adil.alaoui@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "4IIR", Status = "Actif", Average = 14.9m, UpdatedAt = DateTime.UtcNow.AddDays(-6) },
                new Student { Id = Guid.NewGuid(), Code = "STU-030", FirstName = "Ibtissam", LastName = "El Amrani", Email = "ibtissam.elamrani@student.school.com", Program = "Ingénieur Informatique et Réseaux", Level = "5IIR", Status = "Actif", Average = 18.4m, UpdatedAt = DateTime.UtcNow.AddDays(-1) }
            };

            context.Students.AddRange(seedStudents);
            await context.SaveChangesAsync();
            logger.LogInformation("30 étudiants de base ajoutés.");
        }

        // 4. SEED ADMIN
        if (!await context.AdminUsers.AnyAsync())
        {
            var adminEmail = configuration["SeedAdmin:Email"] ?? "admin@school.com";
            var adminPassword = configuration["SeedAdmin:Password"] ?? "Admin123!";

            context.AdminUsers.Add(new AdminUser
            {
                Id = Guid.NewGuid(),
                Email = adminEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
                Role = "admin"
            });
            await context.SaveChangesAsync();
            logger.LogInformation("Admin par défaut créé ({Email})", adminEmail);
        }

        // 5. SEED SETTINGS
        if (!await context.AppSettings.AnyAsync())
        {
            context.AppSettings.AddRange(
                new AppSetting { Id = Guid.NewGuid(), Key = "school.name", Value = "Académie Digitale" },
                new AppSetting { Id = Guid.NewGuid(), Key = "school.address", Value = "123 Avenue de la Connaissance, Rabat" },
                new AppSetting { Id = Guid.NewGuid(), Key = "school.supportEmail", Value = "support@school.com" },
                new AppSetting { Id = Guid.NewGuid(), Key = "school.timezone", Value = "GMT+1 (Casablanca)" }
            );
            await context.SaveChangesAsync();
        }

        // 6. SEED BIG DATA GRADES (User Request)
        // Clear all existing enrollments
        var allEnrollments = await context.Enrollments.ToListAsync();
        if (allEnrollments.Any())
        {
            context.Enrollments.RemoveRange(allEnrollments);
            await context.SaveChangesAsync();
            logger.LogInformation("Toutes les anciennes notes ont été supprimées.");
        }

        var bigDataCourse = await context.Courses.FirstOrDefaultAsync(c => c.Title == "Big Data");
        if (bigDataCourse != null)
        {
            var students = await context.Students.Take(30).ToListAsync();
            if (students.Count >= 30)
            {
                var newEnrollments = new List<Enrollment>();
                var rnd = new Random();
                var statuses = new[] { "Validée", "En attente", "Rejetée" };

                foreach (var student in students)
                {
                    newEnrollments.Add(new Enrollment
                    {
                        Id = Guid.NewGuid(),
                        StudentId = student.Id,
                        CourseId = bigDataCourse.Id,
                        Score = rnd.Next(0, 21),
                        Status = statuses[rnd.Next(statuses.Length)],
                        SessionType = "Examen",
                        Comment = "Projet Big Data",
                        UpdatedAt = DateTime.UtcNow,
                        Code = $"NOTE-{rnd.Next(1000, 9999)}"
                    });
                }

                context.Enrollments.AddRange(newEnrollments);
                await context.SaveChangesAsync();
                logger.LogInformation($"Ajout de {newEnrollments.Count} notes pour le cours Big Data.");
            }
        }
    }
}
