using ExamHub.Models;
using ExamHub.Models.Enums;
using Microsoft.AspNetCore.Identity;

namespace ExamHub.Data;

public static class DbInitializer
{
    public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUsers>>();

        // 1. إنشاء الأدوار الثلاثة انطلاقاً من UserRole enum
        string[] roleNames =
        {
            UserRole.Admin.ToString(),
            UserRole.Teacher.ToString(),
            UserRole.Student.ToString()
        };

        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // 2. إنشاء حساب مدير افتراضي في حال عدم وجوده
        const string adminEmail = "admin@examhub.com";
        var existingAdmin = await userManager.FindByEmailAsync(adminEmail);

        if (existingAdmin is null)
        {
            var adminUser = new ApplicationUsers
            {
                UserName = adminEmail,
                Email = adminEmail,
                fullName = "System Administrator",
                userRole = UserRole.Admin,
                isActive = true,
                EmailConfirmed = true,
                SpecializationId = null
            };

            var createResult = await userManager.CreateAsync(adminUser, "Admin@123");

            if (createResult.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, UserRole.Admin.ToString());
            }
        }
    }
}