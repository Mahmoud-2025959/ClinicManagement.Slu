using ClinicManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Infrastructure.Extentions
{
    public static class IdentityExtensions
    {
        public static IdentityResponse ToIdentityResponse(this IdentityResult identityResult)
        {
            return identityResult.Succeeded
                ? IdentityResponse.Success(identityResult.ToString())
                : IdentityResponse.Fail(identityResult.ToString());
        }
    }
}
