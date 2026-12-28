
using System.Reflection;

namespace AppStarter.Domain.Constants
{
    public static class PermissionNames
    {
        public static class Users
        {
            public const string View = "Users.View";
            public const string Create = "Users.Create";
            public const string Edit = "Users.Edit";
            public const string Delete = "Users.Delete";

            public static List<string> All =>
            [
                View, Create, Edit, Delete
            ];
        }

        public static class UserRoles
        {
            public const string View = "UserRoles.View";
            public const string Create = "UserRoles.Create";
            public const string Edit = "UserRoles.Edit";
            public const string Delete = "UserRoles.Delete";
            public static List<string> All =>
            [
                View, Create, Edit, Delete
            ];
        }

        public static class UsersPermissions
        {
            public const string View = "UsersPermissions.View";
            public const string Edit = "UsersPermissions.Edit";
            public static List<string> All =>
            [
                View, Edit
            ];
        }
        public static class Banners
        {
            public const string View = "Banners.View";
            public const string Create = "Banners.Create";
            public const string Edit = "Banners.Edit";
            public const string Delete = "Banners.Delete";
            public static List<string> All =>
            [
                View, Create, Edit, Delete
            ];
        }
        public static class Categories
        {
            public const string View = "Categories.View";
            public const string Create = "Categories.Create";
            public const string Edit = "Categories.Edit";
            public const string Delete = "Categories.Delete";
            public static List<string> All =>
            [
                View, Create, Edit, Delete
            ];
        }

        public static class Products
        {
            public const string View = "Products.View";
            public const string Create = "Products.Create";
            public const string Edit = "Products.Edit";
            public const string Delete = "Products.Delete";
            public static List<string> All =>
            [
                View, Create, Edit, Delete
            ];
        }


        public static class SiteSettings
        {
            public const string View = "SiteSettings.View";
            public const string Edit = "SiteSettings.Edit";
            public static List<string> All =>
            [
                View, Edit
            ];
        }

        public static List<string> AllPermissions =>
                typeof(PermissionNames)
                .GetNestedTypes(BindingFlags.Public | BindingFlags.Static)
                .SelectMany(t =>
                    t.GetProperty("All", BindingFlags.Public | BindingFlags.Static)
                     ?.GetValue(null) as IEnumerable<string> ?? Enumerable.Empty<string>()
                )
                .ToList();

        public static List<PermissionGroup> GetGroupedPermissions()
        {
            var groups = typeof(PermissionNames)
                .GetNestedTypes(BindingFlags.Public | BindingFlags.Static)
                .Select(t =>
                {
                    var groupName = t.Name;
                    var allProperty = t.GetProperty("All", BindingFlags.Public | BindingFlags.Static);

                    var permissions = allProperty?.GetValue(null) as IEnumerable<string>;

                    return new PermissionGroup
                    {
                        GroupName = groupName,
                        Permissions = permissions?.ToList() ?? []
                    };
                })
                .ToList();

            return groups;
        }
    }

    public class PermissionGroup
    {
        public string GroupName { get; set; } // e.g., "Users", "Roles"
        public List<string> Permissions { get; set; } = [];
    }
}
