using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Utilities;

namespace CrossExchange.Doyen.Test
{
    [TestClass]
    public class EncryptionTests
    {
        public static IEnumerable<object[]> Passwords =>
            new List<object[]>
            {
                new object[] { "password123" },
                new object[] { "123456" },
                new object[] { "P@ssw0rd!" },
                new object[] { "qwerty" },
                new object[] { "letmein" }
            };

        [TestMethod]
        [DynamicData(nameof(Passwords))]
        public void TestEncryptDecrypt(string password)
        {
            // Arrange
            string originalText = "This is a test string for encryption.";
            string encryptedFilePath = Path.Combine(Path.GetTempPath(), "encryptedTest.enc");
            string decryptedFilePath = Path.Combine(Path.GetTempPath(), "decryptedTest.txt");
            // Act
            //EncryptionHelper.EncryptTextToFile(originalText, encryptedFilePath);
            //EncryptionHelper.DecryptFileToText(encryptedFilePath);
            // Assert
            string decryptedText = File.ReadAllText(decryptedFilePath);
            Assert.AreEqual(originalText, decryptedText);
            // Cleanup
            if (File.Exists(encryptedFilePath)) File.Delete(encryptedFilePath);
            if (File.Exists(decryptedFilePath)) File.Delete(decryptedFilePath);
        }
    }
}
