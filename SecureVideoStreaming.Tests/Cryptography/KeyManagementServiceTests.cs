using SecureVideoStreaming.Services.Cryptography.Implementations;
using Xunit;

namespace SecureVideoStreaming.Tests.Cryptography
{
    public class KeyManagementServiceTests : IDisposable
    {
        private readonly string _testKeysPath;
        private readonly KeyManagementService _service;

        public KeyManagementServiceTests()
        {
            // Use a temporary isolated directory for each test run
            _testKeysPath = Path.Combine(Path.GetTempPath(), "svs_test_keys_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_testKeysPath);

            // Redirect the service to use the temp directory by setting the working directory context
            Environment.CurrentDirectory = _testKeysPath;

            _service = new KeyManagementService(new RsaService(), new HashService());
        }

        [Fact]
        public void ServerKeysExist_AfterConstruction_ShouldReturnTrue()
        {
            Assert.True(_service.ServerKeysExist());
        }

        [Fact]
        public void BackupsExist_AfterConstruction_ShouldReturnTrue()
        {
            // A backup is created automatically during GenerateServerKeyPair
            Assert.True(_service.BackupsExist());
        }

        [Fact]
        public void BackupServerKeys_ShouldCreateBackupFiles()
        {
            _service.BackupServerKeys();

            Assert.True(_service.BackupsExist());
        }

        [Fact]
        public void GetServerPrivateKey_ShouldReturnValidPem()
        {
            var privateKey = _service.GetServerPrivateKey();

            Assert.NotNull(privateKey);
            Assert.Contains("PRIVATE KEY", privateKey);
        }

        [Fact]
        public void GetServerPublicKey_ShouldReturnValidPem()
        {
            var publicKey = _service.GetServerPublicKey();

            Assert.NotNull(publicKey);
            Assert.Contains("PUBLIC KEY", publicKey);
        }

        [Fact]
        public void RestoreServerKeysFromBackup_WhenPrimaryKeysMissing_ShouldRestore()
        {
            // Capture original key content
            var originalPrivateKey = _service.GetServerPrivateKey();

            // Delete primary key files to simulate loss
            var keysPath = Path.Combine(_testKeysPath, "Storage", "Keys");
            File.Delete(Path.Combine(keysPath, "server_private_key.pem"));
            File.Delete(Path.Combine(keysPath, "server_public_key.pem"));

            Assert.False(_service.ServerKeysExist());

            // Restore from backup
            var restored = _service.RestoreServerKeysFromBackup();

            Assert.True(restored);
            Assert.True(_service.ServerKeysExist());

            var restoredPrivateKey = _service.GetServerPrivateKey();
            Assert.Equal(originalPrivateKey, restoredPrivateKey);
        }

        [Fact]
        public void RestoreServerKeysFromBackup_WhenNoBackupsExist_ShouldReturnFalse()
        {
            // Remove the backup directory contents
            var backupsPath = Path.Combine(_testKeysPath, "Storage", "Keys", "Backups");
            foreach (var file in Directory.GetFiles(backupsPath))
            {
                File.Delete(file);
            }

            var result = _service.RestoreServerKeysFromBackup();

            Assert.False(result);
        }

        [Fact]
        public void GetServerPrivateKey_WhenPrimaryMissingButBackupExists_ShouldReturnKey()
        {
            // Arrange: ensure backup exists (it should from construction)
            Assert.True(_service.BackupsExist());

            // Delete the primary key file
            var keysPath = Path.Combine(_testKeysPath, "Storage", "Keys");
            File.Delete(Path.Combine(keysPath, "server_private_key.pem"));
            // Also delete public key so ServerKeysExist returns false until restore
            File.Delete(Path.Combine(keysPath, "server_public_key.pem"));

            // Act: GetServerPrivateKey should auto-restore from backup
            var privateKey = _service.GetServerPrivateKey();

            // Assert
            Assert.NotNull(privateKey);
            Assert.Contains("PRIVATE KEY", privateKey);
        }

        [Fact]
        public void DeriveHmacKeyForUser_ShouldReturnConsistentKey()
        {
            var key1 = _service.DeriveHmacKeyForUser(42, "user@example.com");
            var key2 = _service.DeriveHmacKeyForUser(42, "user@example.com");

            Assert.Equal(key1, key2);
        }

        [Fact]
        public void DeriveHmacKeyForUser_DifferentUsers_ShouldProduceDifferentKeys()
        {
            var key1 = _service.DeriveHmacKeyForUser(1, "user1@example.com");
            var key2 = _service.DeriveHmacKeyForUser(2, "user2@example.com");

            Assert.NotEqual(key1, key2);
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_testKeysPath))
                    Directory.Delete(_testKeysPath, recursive: true);
            }
            catch
            {
                // Best effort cleanup
            }
        }
    }
}
