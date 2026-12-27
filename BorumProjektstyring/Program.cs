using ClassLib.Model;
using ClassLib.Repo;
using ClassLib.Interface;
using ClassLib.Security;
using ClassLib.Service;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace BorumProjektstyring
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

    

            // Add services to the container.
            builder.Services.AddRazorPages();
            builder.Services.Configure<ProfileImageStorageOptions>(
                builder.Configuration.GetSection("ProfileImageStorage"));
            builder.Services.AddScoped<IProfileImageStorage, LocalProfileImageStorage>();
            builder.Services.AddScoped<ProfileImageValidator>();
            builder.Services.AddScoped<UgeseddelValidator>();
            builder.Services.AddScoped<VwTaskWithInfoRepo>();
            builder.Services.AddScoped<TaskRepo>();
            builder.Services.AddScoped<ITaskWithInfoRepo, VwTaskWithInfoRepo>();
            builder.Services.AddScoped<ITaskRepo, TaskRepo>();
            builder.Services.AddScoped<ITimeLogRepo, TimeLogRepo>();
            builder.Services.AddScoped<IAbsenceRepo, AbsenceRepo>();
            builder.Services.AddScoped<IProjectRepo, ProjectRepo>();
            builder.Services.AddScoped<ICustomerRepo, CustomerRepo>();
            builder.Services.AddScoped<IUserRepo, UserRepo>();
            builder.Services.AddScoped<INoteRepo, NoteRepo>();
            builder.Services.AddScoped<IStatusRepo, StatusRepo>();

            builder.Services.AddDbContext<BorumBygDBContext>();
            builder.Services.AddScoped<CustomerRepo>();
            builder.Services.AddScoped<ProjectRepo>();
            builder.Services.AddScoped<UserRepo>();
            builder.Services.AddScoped<StatusRepo>();
            builder.Services.AddScoped<NoteRepo>();
            IUserAuthRepo userRepo = new UserAuthRepo();
            // We are using scoped because we want a new instance of the repository for each HTTP request.
            // This is important for managing database connections and ensuring that each request has its own context.
            builder.Services.AddScoped<IUserAuthRepo, UserAuthRepo>();
            builder.Services.AddScoped<UserService>();
            builder.Services.AddScoped<AdminService>();
            builder.Services.AddScoped<TimeLogFilter>();
            builder.Services.AddScoped<UgeseddelService>();


            builder.Services.Configure<CookiePolicyOptions>(options =>
            {
                // This lambda determines whether user consent for non-essential cookies is needed for a given request.
                options.CheckConsentNeeded = context => true;
                options.MinimumSameSitePolicy = SameSiteMode.None;
            });

            builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/Login"; // Set the login page path
                    options.AccessDeniedPath = "/AccessDenied"; // Set the access denied page path
                });

            builder.Services.AddAuthorization(options =>
            {
                // Set the fallback policy to require authentication for all pages by default (except those explicitly marked with [AllowAnonymous])
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();

                options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
                options.AddPolicy("Koordinator", policy => policy.RequireRole("Koordinator"));
                options.AddPolicy("Bruger", policy => policy.RequireRole("Bruger"));
                options.AddPolicy("Profile", policy =>
                    policy.RequireRole("Koordinator", "Bruger"));
            });

            builder.Services.AddMvc().AddRazorPagesOptions(options =>
            {
                options.Conventions.AuthorizeFolder("/Admin", "Admin");
                options.Conventions.AuthorizeFolder("/Profile", "Profile");
            });

            



            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.UseRouting();

            app.UseAuthentication();


            // Custom middleware to enforce password change for users with MustChangePassword claim = TRUE
            app.Use(async (context, next) =>
            {
                var mustChangePassword =
                    context.User.Identity?.IsAuthenticated == true &&
                    context.User.HasClaim("MustChangePassword", "true");

                var path = context.Request.Path;
                var isAllowedPath =
                    path.StartsWithSegments("/ChangePassword") ||
                    path.StartsWithSegments("/Login") ||
                    path.StartsWithSegments("/Logout") ||
                    path.StartsWithSegments("/css") ||
                    path.StartsWithSegments("/js") ||
                    path.StartsWithSegments("/lib") ||
                    path.StartsWithSegments("/taskdetails.css") ||
                    path.StartsWithSegments("/Projektdetaljer.css");

                if (mustChangePassword && !isAllowedPath)
                {
                    context.Response.Redirect("/ChangePassword");
                    return;
                }

                await next();
            });

            // Serve the taskdetails.css file from the Pages folder. This is not needed and should be removed if the file is moved to wwwroot.
            app.MapGet("/taskdetails.css", (IWebHostEnvironment environment) =>
            {
                var stylesheetPath = Path.Combine(
                    environment.ContentRootPath,
                    "Pages",
                    "taskdetails.css");

                return TypedResults.PhysicalFile(stylesheetPath, "text/css");
            });

            // Serve the Projektdetaljer.css file from the Pages folder. This is not needed and should be removed if the file is moved to wwwroot.
            app.MapGet("/Projektdetaljer.css", (IWebHostEnvironment environment) =>
            {
                var stylesheetPath = Path.Combine(
                    environment.ContentRootPath,
                    "Pages",
                    "Projektdetaljer.css");

                return TypedResults.PhysicalFile(stylesheetPath, "text/css");
            });

            app.UseAuthorization();

            // Static assets must be publicly accessible because the login page needs
            // its CSS, JavaScript, images, and fonts before a user is authenticated.
            // This does not make Razor Pages anonymous; the fallback policy still
            // requires authentication for pages unless they use [AllowAnonymous].
            app.MapStaticAssets()
               .AllowAnonymous();

            app.MapRazorPages()
               .WithStaticAssets();

            app.Run();
        }
    }
}
