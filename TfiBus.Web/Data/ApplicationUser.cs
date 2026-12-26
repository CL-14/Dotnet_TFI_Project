using Microsoft.AspNetCore.Identity;

namespace TfiBus.Web.Data;

// One contributor or admin account. IdentityUser already has everything a login needs (email,
// password hash, lockout fields, security stamp), so nothing is added here yet. It is its own class
// so that extra columns can be added later through a migration without changing the rest of the code.
public class ApplicationUser : IdentityUser
{
}
