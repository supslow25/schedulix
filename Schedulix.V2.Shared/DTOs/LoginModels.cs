using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Schedulix.V2.Shared.DTOs
{
    //Client gui len
    public record LoginRequest(string Username, string Password);
    //Server tra ve
    public record LoginResponse(bool Success, string Message, string? Token, int? UserId);
}
