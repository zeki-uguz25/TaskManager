namespace TaskManager.Service.Tasks.Resources {
    using System;

    public class ValidationMessages {
        private static global::System.Resources.ResourceManager resourceMan;
        private static global::System.Globalization.CultureInfo resourceCulture;

        public static global::System.Resources.ResourceManager ResourceManager {
            get {
                if (object.ReferenceEquals(resourceMan, null)) {
                    resourceMan = new global::System.Resources.ResourceManager("TaskManager.Service.Tasks.Resources.ValidationMessages", typeof(ValidationMessages).Assembly);
                }
                return resourceMan;
            }
        }

        public static global::System.Globalization.CultureInfo Culture {
            get { return resourceCulture; }
            set { resourceCulture = value; }
        }

        public static string Title_Required => ResourceManager.GetString("Title.Required", resourceCulture)!;
        public static string Title_MaxLength => ResourceManager.GetString("Title.MaxLength", resourceCulture)!;
        public static string Description_MaxLength => ResourceManager.GetString("Description.MaxLength", resourceCulture)!;
        public static string MaxAssigneeCount_GreaterThanZero => ResourceManager.GetString("MaxAssigneeCount.GreaterThanZero", resourceCulture)!;
    }
}
