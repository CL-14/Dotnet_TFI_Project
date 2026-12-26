using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace TfiBus.Web.Data;

// The website's own database (app.db), handled by Entity Framework Core (EF Core).
// IdentityDbContext adds the Identity tables (AspNetUsers, AspNetRoles, ...). Later the
// missed-bus reports get their own table here too.
//
// This is a different database from collector.db on purpose: the collector's data is only ever read
// by the website, with plain SQL, so nothing done here can damage it (docs/identity-design.md, section 4).
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
}
