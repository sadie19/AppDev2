using Microsoft.AspNetCore.Mvc;
namespace StudentAPI;

[ApiController]
[Route("api/[controller]")]
public class StudentController : ControllerBase
{
    // Data
    private static readonly List<Student> students = new List<Student>
    {
        new Student { Id = 1, Name = "Alice Johnson", Age = 20, course = "Computer Science" },
        new Student { Id = 2, Name = "Bob Smith", Age = 22, course = "Mathematics" },
        new Student { Id = 3, Name = "Clara Davis", Age = 21, course = "Physics" },
        new Student { Id = 4, Name = "David Lee", Age = 23, course = "Engineering" },
        new Student { Id = 5, Name = "Eva Martinez", Age = 19, course = "Biology" }
    };

    [HttpGet()]
    [Route("getall")]
    public ActionResult<List<Student>> Get()
    {
        return Ok(students);
    }

    [HttpGet("{id}")]
    public ActionResult<Student> Get(int id)
    {
        var student = students.FirstOrDefault(s => s.Id == id);
        if (student == null)
        {
            return NotFound("Student not found with ID: " + id);
        }
        return Ok(student);
    }

    [HttpPost]
    public ActionResult<Student> Post(Student student)
    {
        student.Id = students.Max(s => s.Id) + 1; // Auto-increment ID
        students.Add(student);
        return CreatedAtAction(nameof(Get), new { id = student.Id }, student);
    }

    [HttpPut("{id}")]
    public ActionResult Put(int id, Student student)
    {
        var existingStudent = students.FirstOrDefault(s => s.Id == id);
        if (existingStudent == null)
        {
            return NotFound();
        }
        students.Remove(existingStudent);
        student.Id = id;
        students.Add(student);
        return Ok(student);
    }

    [HttpDelete("{id}")]
    public ActionResult Delete(int id)
    {
        var student = students.FirstOrDefault(s => s.Id == id);
        if (student == null)
        {
            return NotFound();
        }
        students.Remove(student);
        return NoContent();
    }
}