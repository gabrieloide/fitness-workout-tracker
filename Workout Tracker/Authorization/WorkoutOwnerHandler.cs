using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Workout_Tracker.Models;

namespace Workout_Tracker.Authorization
{
    public class WorkoutOwnerHandler : AuthorizationHandler<WorkoutOwnerRequirement, Workouts>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, WorkoutOwnerRequirement requirement, Workouts resource)
        {
            var userIdClaim = int.Parse(context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            // Check if the user has the "WorkoutOwner" claim
            if (resource.userId == userIdClaim)
            {
                context.Succeed(requirement);
            }
            return Task.CompletedTask;
        }
    
    }
    public class WorkoutOwnerRequirement : IAuthorizationRequirement { }
}
