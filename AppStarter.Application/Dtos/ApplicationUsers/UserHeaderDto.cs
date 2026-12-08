using AppStarter.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Application.Dtos.ApplicationUsers
{
    public class UserHeaderDto
    {
        public string FullName { get; set; }
        public Gender? Gender { get; set; }
        public string ProfilePhotoPath { get; set; }
    }
}
