namespace TaskManager.Service.Support.Resources {
    using System;

    public class ValidationMessages {
        private static global::System.Resources.ResourceManager resourceMan;
        private static global::System.Globalization.CultureInfo resourceCulture;

        public static global::System.Resources.ResourceManager ResourceManager {
            get {
                if (object.ReferenceEquals(resourceMan, null)) {
                    resourceMan = new global::System.Resources.ResourceManager("TaskManager.Service.Support.Resources.ValidationMessages", typeof(ValidationMessages).Assembly);
                }
                return resourceMan;
            }
        }

        public static global::System.Globalization.CultureInfo Culture {
            get { return resourceCulture; }
            set { resourceCulture = value; }
        }

        public static string Subject_Required => ResourceManager.GetString("Subject.Required", resourceCulture)!;
        public static string Subject_MaxLength => ResourceManager.GetString("Subject.MaxLength", resourceCulture)!;
        public static string Body_Required => ResourceManager.GetString("Body.Required", resourceCulture)!;
        public static string Body_MaxLength => ResourceManager.GetString("Body.MaxLength", resourceCulture)!;
        public static string Response_Required => ResourceManager.GetString("Response.Required", resourceCulture)!;
        public static string Response_MaxLength => ResourceManager.GetString("Response.MaxLength", resourceCulture)!;
    }
}
