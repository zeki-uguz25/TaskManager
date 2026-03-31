namespace TaskManager.Service.Messaging.Resources {
    using System;

    public class ValidationMessages {
        private static global::System.Resources.ResourceManager resourceMan;
        private static global::System.Globalization.CultureInfo resourceCulture;

        public static global::System.Resources.ResourceManager ResourceManager {
            get {
                if (object.ReferenceEquals(resourceMan, null)) {
                    resourceMan = new global::System.Resources.ResourceManager("TaskManager.Service.Messaging.Resources.ValidationMessages", typeof(ValidationMessages).Assembly);
                }
                return resourceMan;
            }
        }

        public static global::System.Globalization.CultureInfo Culture {
            get { return resourceCulture; }
            set { resourceCulture = value; }
        }

        public static string TargetUser_Required => ResourceManager.GetString("TargetUser.Required", resourceCulture)!;
        public static string TargetUser_CannotBeSelf => ResourceManager.GetString("TargetUser.CannotBeSelf", resourceCulture)!;
        public static string Content_Required => ResourceManager.GetString("Content.Required", resourceCulture)!;
        public static string Content_MaxLength => ResourceManager.GetString("Content.MaxLength", resourceCulture)!;
    }
}
