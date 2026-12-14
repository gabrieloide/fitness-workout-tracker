using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Workout_Tracker.Models;

namespace Workout_Tracker.Authorization
{
    public class WorkoutOwnerHandler : AuthorizationHandler<WorkoutOwnerRequirement, Workouts>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, WorkoutOwnerRequirement requirement, Workouts resource)
        {
            var rawId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(rawId, out var userIdClaim) && resource.userId == userIdClaim)
            {
                context.Succeed(requirement);
            }
            return Task.CompletedTask;
        }
    
    }
    public class WorkoutOwnerRequirement : IAuthorizationRequirement { }
}
