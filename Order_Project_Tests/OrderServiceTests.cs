using Moq;
using Order_Project.Models;
using Order_Project.Services;
using Order_Project.Services.Intefraces;

namespace Order_Project_Tests
{
    public class OrderServiceTests
    {
        private readonly Mock<IInventoryService> _inventoryMock;
        private readonly Mock<IPaymentService> _paymentMock;
        private readonly Mock<INotificationService> _notificationMock;
        private readonly OrderService _service;

        public OrderServiceTests()
        {
            _inventoryMock = new Mock<IInventoryService>();
            _paymentMock = new Mock<IPaymentService>();
            _notificationMock = new Mock<INotificationService>();

            _service = new OrderService(_inventoryMock.Object, _paymentMock.Object, _notificationMock.Object);
        }

        /// <summary>
        /// Перевіряє успішне створення замовлення при наявності товару та успішній оплаті
        /// Використовує: Assert.NotNull, Assert.Equal, Assert.True
        /// </summary>
        [Fact]
        public void CreateOrder_WithValidData_ReturnsOrder()
        {
            // Arrange
            _inventoryMock.Setup(x => x.CheckStock("Laptop", 1)).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var result = _service.CreateOrder("Laptop", 1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Laptop", result.Product);
            Assert.Equal(1, result.Quantity);
            Assert.True(result.IsPaid);
        }

        /// <summary>
        /// Перевіряє, що ID нового замовлення відрізняється від існуючого
        /// Використовує: Assert.NotEqual
        /// </summary>
        [Fact]
        public void CreateOrder_MultipleOrders_HaveDifferentIds()
        {
            // Arrange
            _inventoryMock.Setup(x => x.CheckStock(It.IsAny<string>(), It.IsAny<int>())).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var firstOrder = _service.CreateOrder("Laptop", 1);
            var secondOrder = _service.CreateOrder("Phone", 2);

            // Assert
            Assert.NotEqual(firstOrder.Id, secondOrder.Id);
        }

        /// <summary>
        /// Перевіряє викидання винятку при недостатній кількості товару на складі
        /// Використовує: Assert.Throws
        /// </summary>
        [Fact]
        public void CreateOrder_NotEnoughStock_ThrowsException()
        {
            // Arrange
            _inventoryMock.Setup(x => x.CheckStock("Laptop", 5)).Returns(false);

            // Act & Assert
            var exception = Assert.Throws<InvalidOperationException>(() => _service.CreateOrder("Laptop", 5));
            Assert.Equal("Not enough stock.", exception.Message);
        }

        /// <summary>
        /// Перевіряє викидання винятку при некоректних вхідних даних
        /// Використовує: Assert.Throws
        /// </summary>
        [Fact]
        public void CreateOrder_InvalidInput_ThrowsArgumentException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => _service.CreateOrder("", 1));
            Assert.Throws<ArgumentException>(() => _service.CreateOrder("Laptop", 0));
        }

        /// <summary>
        /// Перевіряє, що при неуспішній оплаті товар повертається на склад
        /// Використовує: Verify(Times.Once), Assert.Throws
        /// </summary>
        [Fact]
        public void CreateOrder_PaymentFailed_IncreasesStockBack()
        {
            // Arrange
            _inventoryMock.Setup(x => x.CheckStock("Laptop", 1)).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(false);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => _service.CreateOrder("Laptop", 1));
            _inventoryMock.Verify(x => x.IncreaseStock("Laptop", 1), Times.Once);
        }

        /// <summary>
        /// Перевіряє успішне оновлення замовлення з коректними даними
        /// Використовує: Assert.True, Assert.Equal
        /// </summary>
        [Fact]
        public void UpdateOrder_ValidData_ReturnsTrueAndUpdatesQuantity()
        {
            // Arrange
            _inventoryMock.Setup(x => x.CheckStock("Laptop", 1)).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(true);
            var order = _service.CreateOrder("Laptop", 1);

            // Act
            var result = _service.UpdateOrder(order.Id, 3);

            // Assert
            Assert.True(result);
            var updatedOrder = _service.GetOrders().First();
            Assert.Equal(3, updatedOrder.Quantity);
        }

        /// <summary>
        /// Перевіряє неуспішне оновлення неіснуючого замовлення
        /// Використовує: Assert.False
        /// </summary>
        [Fact]
        public void UpdateOrder_NonExistingOrder_ReturnsFalse()
        {
            // Act
            var result = _service.UpdateOrder(999, 3);

            // Assert
            Assert.False(result);
        }

        /// <summary>
        /// Перевіряє успішне видалення замовлення
        /// Використовує: Assert.True, Assert.Empty, Verify(Times.Once)
        /// </summary>
        [Fact]
        public void RemoveOrder_ExistingOrder_ReturnsTrueAndIncreasesStock()
        {
            // Arrange
            _inventoryMock.Setup(x => x.CheckStock("Laptop", 2)).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(true);
            var order = _service.CreateOrder("Laptop", 2);

            // Act
            var result = _service.RemoveOrder(order.Id);

            // Assert
            Assert.True(result);
            Assert.Empty(_service.GetOrders());
            _inventoryMock.Verify(x => x.IncreaseStock("Laptop", 2), Times.Once);
        }

        /// <summary>
        /// Перевіряє, що сповіщення відправляється тільки при успішній оплаті
        /// Використовує: Verify(Times.Once), Verify(Times.Never)
        /// </summary>
        [Fact]
        public void CreateOrder_Notification_SentOnlyOnSuccessfulPayment()
        {
            // Arrange - успішна оплата
            _inventoryMock.Setup(x => x.CheckStock("Laptop", 1)).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act & Assert для успішної оплати
            _service.CreateOrder("Laptop", 1);
            _notificationMock.Verify(x => x.SendConfirmation(It.IsAny<Order>()), Times.Once);

            // Arrange - неуспішна оплата
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(false);

            // Act & Assert для неуспішної оплати
            Assert.Throws<InvalidOperationException>(() => _service.CreateOrder("Laptop", 1));
            _notificationMock.Verify(x => x.SendConfirmation(It.IsAny<Order>()), Times.Once); // Не змінилось
        }

        /// <summary>
        /// Перевіряє роботу методу з різними наборами даних
        /// Використовує: [Theory], [InlineData], Assert.NotNull, Assert.Equal
        /// </summary>
        [Theory]
        [InlineData("Phone", 1)]
        [InlineData("Tablet", 2)]
        [InlineData("Monitor", 3)]
        public void CreateOrder_WithDifferentProducts_ReturnsCorrectOrder(string product, int quantity)
        {
            // Arrange
            _inventoryMock.Setup(x => x.CheckStock(product, quantity)).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var result = _service.CreateOrder(product, quantity);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(product, result.Product);
            Assert.Equal(quantity, result.Quantity);
        }

        /// <summary>
        /// Перевіряє, що замовлення додається до списку тільки при успішній оплаті
        /// Використовує: Assert.NotEmpty, Assert.Contains, Assert.Empty
        /// </summary>
        [Fact]
        public void CreateOrder_OrderAddedToList_OnlyOnSuccessfulPayment()
        {
            // Arrange - успішна оплата
            _inventoryMock.Setup(x => x.CheckStock("Laptop", 1)).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var result = _service.CreateOrder("Laptop", 1);

            // Assert
            Assert.NotEmpty(_service.GetOrders());
            Assert.Contains(result, _service.GetOrders());

            // Arrange - неуспішна оплата
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(false);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => _service.CreateOrder("Laptop", 1));
            Assert.Single(_service.GetOrders()); // Лише одне замовлення (перше)
        }

        /// <summary>
        /// Перевіряє виклик методу з конкретними аргументами за допомогою предиката
        /// Використовує: It.Is(predicate), Verify
        /// </summary>
        [Fact]
        public void CreateOrder_WithSpecificOrder_CallsPaymentWithCorrectOrder()
        {
            // Arrange
            _inventoryMock.Setup(x => x.CheckStock("Laptop", 1)).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var result = _service.CreateOrder("Laptop", 1);

            // Assert
            _paymentMock.Verify(x => x.ProcessPayment(
                It.Is<Order>(o => o.Product == "Laptop" && o.Quantity == 1)), Times.Once);
        }

        /// <summary>
        /// Перевіряє, що метод викликається з будь-яким замовленням
        /// Використовує: It.IsAny(), Verify
        /// </summary>
        [Fact]
        public void CreateOrder_WithAnyOrder_CallsPaymentService()
        {
            // Arrange
            _inventoryMock.Setup(x => x.CheckStock("Laptop", 1)).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var result = _service.CreateOrder("Laptop", 1);

            // Assert
            _paymentMock.Verify(x => x.ProcessPayment(It.IsAny<Order>()), Times.Once);
        }

        /// <summary>
        /// Перевіряє точну кількість викликів методу зменшення запасу
        /// Використовує: Verify(Times.Exactly)
        /// </summary>
        [Fact]
        public void CreateOrder_ReducesStockExactlyOnce()
        {
            // Arrange
            _inventoryMock.Setup(x => x.CheckStock("Laptop", 1)).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var result = _service.CreateOrder("Laptop", 1);

            // Assert
            _inventoryMock.Verify(x => x.ReduceStock("Laptop", 1), Times.Exactly(1));
        }

        /// <summary>
        /// Перевіряє, що метод перевірки запасу викликається хоча б один раз
        /// Використовує: Verify(Times.AtLeastOnce)
        /// </summary>
        [Fact]
        public void CreateOrder_ChecksStockAtLeastOnce()
        {
            // Arrange
            _inventoryMock.Setup(x => x.CheckStock("Laptop", 1)).Returns(true);
            _paymentMock.Setup(x => x.ProcessPayment(It.IsAny<Order>())).Returns(true);

            // Act
            var result = _service.CreateOrder("Laptop", 1);

            // Assert
            _inventoryMock.Verify(x => x.CheckStock(It.IsAny<string>(), It.IsAny<int>()), Times.AtLeastOnce());
        }
    }
}
