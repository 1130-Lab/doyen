using Drasil.VenueSharp;

namespace VenueSharp.Tests
{
    /// <summary>
    /// Tests for SocketConfig data model
    /// </summary>
    [TestClass]
    public class SocketConfigTests
    {
        [TestMethod]
        public void SocketConfig_DefaultConstructor_PropertiesInitialized()
        {
            // Act
            var config = new SocketConfig();

            // Assert
            Assert.IsNotNull(config, "Config should not be null");
        }

        [TestMethod]
        public void SocketConfig_SetProperties_ValuesArePreserved()
        {
            // Arrange
            var config = new SocketConfig();

            // Act
            config.DataPublisherAddress = "127.0.0.1";
            config.DataPublisherPort = 5555;
            config.DataRouterAddress = "127.0.0.1";
            config.DataRouterPort = 5556;
            config.OrderRouterAddress = "127.0.0.1";
            config.OrderRouterPort = 5557;
            config.OrderPublisherAddress = "127.0.0.1";
            config.OrderPublisherPort = 5558;

            // Assert
            Assert.AreEqual("127.0.0.1", config.DataPublisherAddress);
            Assert.AreEqual(5555, config.DataPublisherPort);
            Assert.AreEqual("127.0.0.1", config.DataRouterAddress);
            Assert.AreEqual(5556, config.DataRouterPort);
            Assert.AreEqual("127.0.0.1", config.OrderRouterAddress);
            Assert.AreEqual(5557, config.OrderRouterPort);
            Assert.AreEqual("127.0.0.1", config.OrderPublisherAddress);
            Assert.AreEqual(5558, config.OrderPublisherPort);
        }

        [TestMethod]
        public void SocketConfig_AllAddresses_CanBeNull()
        {
            // Arrange
            var config = new SocketConfig
            {
                DataPublisherAddress = null,
                DataRouterAddress = null,
                OrderRouterAddress = null,
                OrderPublisherAddress = null
            };

            // Assert
            Assert.IsNull(config.DataPublisherAddress);
            Assert.IsNull(config.DataRouterAddress);
            Assert.IsNull(config.OrderRouterAddress);
            Assert.IsNull(config.OrderPublisherAddress);
        }

        [TestMethod]
        public void SocketConfig_Ports_AcceptValidRange()
        {
            // Arrange
            var config = new SocketConfig();

            // Act & Assert - typical valid ports
            config.DataPublisherPort = 1024;
            Assert.AreEqual(1024, config.DataPublisherPort);

            config.DataPublisherPort = 65535;
            Assert.AreEqual(65535, config.DataPublisherPort);

            config.DataPublisherPort = 8080;
            Assert.AreEqual(8080, config.DataPublisherPort);
        }

        [TestMethod]
        public void SocketConfig_InitializerSyntax_WorksCorrectly()
        {
            // Act
            var config = new SocketConfig
            {
                DataPublisherAddress = "192.168.1.1",
                DataPublisherPort = 5555,
                DataRouterAddress = "192.168.1.2",
                DataRouterPort = 5556,
                OrderRouterAddress = "192.168.1.3",
                OrderRouterPort = 5557,
                OrderPublisherAddress = "192.168.1.4",
                OrderPublisherPort = 5558
            };

            // Assert
            Assert.AreEqual("192.168.1.1", config.DataPublisherAddress);
            Assert.AreEqual(5555, config.DataPublisherPort);
            Assert.AreEqual("192.168.1.2", config.DataRouterAddress);
            Assert.AreEqual(5556, config.DataRouterPort);
            Assert.AreEqual("192.168.1.3", config.OrderRouterAddress);
            Assert.AreEqual(5557, config.OrderRouterPort);
            Assert.AreEqual("192.168.1.4", config.OrderPublisherAddress);
            Assert.AreEqual(5558, config.OrderPublisherPort);
        }

        [TestMethod]
        public void SocketConfig_WildcardAddress_IsValid()
        {
            // Arrange
            var config = new SocketConfig
            {
                DataPublisherAddress = "*",
                DataRouterAddress = "0.0.0.0"
            };

            // Assert
            Assert.AreEqual("*", config.DataPublisherAddress);
            Assert.AreEqual("0.0.0.0", config.DataRouterAddress);
        }

        [TestMethod]
        public void SocketConfig_IPv6Address_IsSupported()
        {
            // Arrange
            var config = new SocketConfig
            {
                DataPublisherAddress = "::1",  // localhost IPv6
                DataRouterAddress = "2001:db8::1"  // example IPv6
            };

            // Assert
            Assert.AreEqual("::1", config.DataPublisherAddress);
            Assert.AreEqual("2001:db8::1", config.DataRouterAddress);
        }

        [TestMethod]
        public void SocketConfig_Hostname_IsSupported()
        {
            // Arrange
            var config = new SocketConfig
            {
                DataPublisherAddress = "venue-server-1",
                DataRouterAddress = "venue-server-2.example.com"
            };

            // Assert
            Assert.AreEqual("venue-server-1", config.DataPublisherAddress);
            Assert.AreEqual("venue-server-2.example.com", config.DataRouterAddress);
        }
    }
}
