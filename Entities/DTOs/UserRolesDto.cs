using Core.Entities;
using System.Collections.Generic;

namespace Entities.DTOs
{
    public class UserRolesDto : IDto
    {
        public int UserId { get; set; }
        public List<int> OperationClaimIds { get; set; }
    }
}
