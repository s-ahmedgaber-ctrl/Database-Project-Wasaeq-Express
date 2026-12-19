namespace Wasaeq_Express_GUI.Data
{
    /// <summary>
    /// TEMPORARY until Ahmed's login is merged into this project.
    /// Every Client page uses this ID. Afterwards, replace TestUser.ClientId with User.GetUserId()
    /// (search the project for "TestUser.ClientId" to find every place).
    /// Client 18 has requests in several statuses in T18.sql, which makes it good for testing.
    /// </summary>
    public static class TestUser
    {
        public const int ClientId = 18;
    }
}
