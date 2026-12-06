using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ConsultEase.Hubs
{
    [Authorize(Roles = "Admin")]
    public class AdminHub : Hub
    {
    }
}
