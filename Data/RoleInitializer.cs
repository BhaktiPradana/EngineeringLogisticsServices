using EngineeringLogisticService.Models;
using Microsoft.AspNetCore.Identity;

namespace EngineeringLogisticService.Data
{
    public static class RoleInitializer
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            string[] roleNames = { "Manager", "Staff" };

            foreach (var roleName in roleNames)
            {

                var roleExist = await roleManager.RoleExistsAsync(roleName);
                if (!roleExist)
                {

                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }
        }
    }
}
