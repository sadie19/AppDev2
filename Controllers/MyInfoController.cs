
// using Microsoft.AspNetCore.Mvc;
// using Microsoft.Extensions.Options;
// using YourApp.Models;

// [ApiController]
// [Route("api/[controller]")]
// public class InfoControllerReloadable : ControllerBase
// {
//     private readonly MyInfoOptions _myInfo;

//     // Use IOptionsSnapshot for reloadable configuration
//     public InfoControllerReloadable(IOptionsSnapshot<MyInfoOptions> options)
//     {
//         _myInfo = options.Value;
//     }

//     [HttpGet]
//     public IActionResult GetInfo()
//     {
//         return Ok(new
//         {
//             Name = _myInfo.Name,
//             Age = _myInfo.Age,
//             Address = _myInfo.Address,
//             IsStudent = _myInfo.IsStudent,
//             Email = _myInfo.Email,
//             DemoMethod = "IOptionsSnapshot (reloadable)"
//         });
//     }
// }


using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

[ApiController]
[Route("api/[controller]")]
public class MyInfoController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public MyInfoController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet]
    public IActionResult GetInfo()
    {
        string name = _configuration["MyInfo:Name"];
        string age = _configuration["MyInfo:Age"];
        string address = _configuration["MyInfo:Address"];
        string isStudent = _configuration["MyInfo:IsStudent"];
        string email = _configuration["MyInfo:Email"];
        string phone = _configuration["MyInfo:phone"];
        string demoMethod = "IConfiguration";

        return Ok(new
        {
            Name = name,
            Age = age,
            Address = address,
            IsStudent = isStudent,
            Email = email,
            Phone = phone,

            Method = demoMethod
        });
    }
}