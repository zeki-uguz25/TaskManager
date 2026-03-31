namespace TaskManager.Service.Teams.Resources {
    using System;

    public class ValidationMessages {
        private static global::System.Resources.ResourceManager resourceMan;
        private static global::System.Globalization.CultureInfo resourceCulture;

        public static global::System.Resources.ResourceManager ResourceManager {
            get {
                if (object.ReferenceEquals(resourceMan, null)) {
                    resourceMan = new global::System.Resources.ResourceManager("TaskManager.Service.Teams.Resources.ValidationMessages", typeof(ValidationMessages).Assembly);
                }
                return resourceMan;
            }
        }

        public static global::System.Globalization.CultureInfo Culture {
            get { return resourceCulture; }
            set { resourceCulture = value; }
        }

        public static string TeamName_Required => ResourceManager.GetString("TeamName.Required", resourceCulture)!;
        public static string TeamName_MaxLength => ResourceManager.GetString("TeamName.MaxLength", resourceCulture)!;
        public static string Description_MaxLength => ResourceManager.GetString("Description.MaxLength", resourceCulture)!;
        public static string TeamCode_Required => ResourceManager.GetString("TeamCode.Required", resourceCulture)!;
        public static string TeamCode_Length => ResourceManager.GetString("TeamCode.Length", resourceCulture)!;
        public static string VoteTitle_Required => ResourceManager.GetString("VoteTitle.Required", resourceCulture)!;
        public static string VoteTitle_MaxLength => ResourceManager.GetString("VoteTitle.MaxLength", resourceCulture)!;
        public static string Vote_CannotTargetSelf => ResourceManager.GetString("Vote.CannotTargetSelf", resourceCulture)!;
    }
}
