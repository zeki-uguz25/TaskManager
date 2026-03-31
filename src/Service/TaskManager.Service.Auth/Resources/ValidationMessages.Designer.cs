namespace TaskManager.Service.Auth.Resources {
    using System;

    public class ValidationMessages {
        private static global::System.Resources.ResourceManager resourceMan;
        private static global::System.Globalization.CultureInfo resourceCulture;

        public static global::System.Resources.ResourceManager ResourceManager {
            get {
                if (object.ReferenceEquals(resourceMan, null)) {
                    resourceMan = new global::System.Resources.ResourceManager("TaskManager.Service.Auth.Resources.ValidationMessages", typeof(ValidationMessages).Assembly);
                }
                return resourceMan;
            }
        }

        public static global::System.Globalization.CultureInfo Culture {
            get { return resourceCulture; }
            set { resourceCulture = value; }
        }

        public static string FullName_Required => ResourceManager.GetString("FullName.Required", resourceCulture)!;
        public static string FullName_MaxLength => ResourceManager.GetString("FullName.MaxLength", resourceCulture)!;
        public static string Email_Required => ResourceManager.GetString("Email.Required", resourceCulture)!;
        public static string Email_Invalid => ResourceManager.GetString("Email.Invalid", resourceCulture)!;
        public static string Password_Required => ResourceManager.GetString("Password.Required", resourceCulture)!;
        public static string Password_MinLength => ResourceManager.GetString("Password.MinLength", resourceCulture)!;
        public static string NewPassword_Required => ResourceManager.GetString("NewPassword.Required", resourceCulture)!;
        public static string Token_Required => ResourceManager.GetString("Token.Required", resourceCulture)!;
        public static string VerificationToken_Required => ResourceManager.GetString("VerificationToken.Required", resourceCulture)!;
        public static string RefreshToken_Required => ResourceManager.GetString("RefreshToken.Required", resourceCulture)!;
    }
}
