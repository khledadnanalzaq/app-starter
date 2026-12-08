using AppStarter.Application.Resources;
using System.ComponentModel.DataAnnotations;

namespace AppStarter.Web.ViewModel.Account
{
    public class LoginViewModel
    {
        [Display(Name = nameof(Global.UserName), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string UserName { get; set; }


        [Display(Name = nameof(Global.Password), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string Password { get; set; }

        public string? ReturnUrl { get; set; }

        //public bool RememberMe { get; set; }
    }
}
