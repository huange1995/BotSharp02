using BotSharp.Plugin.IntentSlotDemo;
using BotSharp.Plugin.IntentSlotDemo.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;

namespace BotSharp.Plugin.IntentSlotDemo.Tests;

public class IntentSlotDemoTests
{
    private readonly IIntentRoutingService _routingService;
    private readonly Services.IExtendedConversationStateManager _stateManager;
    private readonly ISlotFillingService _slotFillingService;
    private readonly ILogger<IntentSlotDemoTests> _logger;

    public IntentSlotDemoTests(
        IIntentRoutingService routingService,
        Services.IExtendedConversationStateManager stateManager,
        ISlotFillingService slotFillingService,
        ILogger<IntentSlotDemoTests> logger)
    {
        _routingService = routingService;
        _stateManager = stateManager;
        _slotFillingService = slotFillingService;
        _logger = logger;
    }

    public async Task RunAllTests()
    {
        _logger.LogInformation("🚀 Starting Intent Slot Demo Tests...");
        
        await TestPizzaOrderingWorkflow();
        await TestRestaurantBookingWorkflow();
        await TestWeatherQueryWorkflow();
        await TestMultiTurnConversation();
        await TestSlotFillingWithMissingInformation();
        
        _logger.LogInformation("✅ All tests completed successfully!");
    }

    private async Task TestPizzaOrderingWorkflow()
    {
        _logger.LogInformation("\n🍕 Testing Pizza Ordering Workflow...");
        
        var conversationId = "test-pizza-" + Guid.NewGuid().ToString();
        
        // 第一步：用户表达意图
        var intentResult = await _routingService.RouteToAgent(conversationId, "I want to order a pizza", "intent-recognizer");
        _logger.LogInformation($"Intent Recognition: {intentResult.Content}");
        
        // 验证状态
        var states = await _stateManager.GetConversationStates(conversationId);
        Assert.Equal("order_pizza", states["intent"]?.ToString());
        
        // 第二步：提供尺寸信息
        var sizeResult = await _routingService.RouteToAgent(conversationId, "I want a large pizza", "pizza-order-agent");
        _logger.LogInformation($"Size Response: {sizeResult.Content}");
        
        states = await _stateManager.GetConversationStates(conversationId);
        Assert.Equal("large", states["size"]?.ToString());
        
        // 第三步：提供配料信息
        var toppingsResult = await _routingService.RouteToAgent(conversationId, "With cheese and pepperoni", "pizza-order-agent");
        _logger.LogInformation($"Toppings Response: {toppingsResult.Content}");
        
        states = await _stateManager.GetConversationStates(conversationId);
        if (!states.ContainsKey("toppings")) throw new Exception("Toppings not found");
        var toppings = states["toppings"] as List<string>;
        if (toppings == null || !toppings.Contains("cheese")) throw new Exception("Cheese topping not found");
        
        // 第四步：提供地址信息
        var addressResult = await _routingService.RouteToAgent(conversationId, "Deliver to 123 Main Street, New York", "pizza-order-agent");
        _logger.LogInformation($"Address Response: {addressResult.Content}");
        
        states = await _stateManager.GetConversationStates(conversationId);
        Assert.Equal("123 Main Street, New York", states["address"]?.ToString());
        
        // 第五步：提供电话号码（可选）
        var phoneResult = await _routingService.RouteToAgent(conversationId, "My phone is 555-123-4567", "pizza-order-agent");
        _logger.LogInformation($"Phone Response: {phoneResult.Content}");
        
        // 验证最终订单
        Assert.Contains("order placed", phoneResult.Content.ToLower());
        
        _logger.LogInformation("✅ Pizza ordering workflow test passed!");
    }

    private async Task TestRestaurantBookingWorkflow()
    {
        _logger.LogInformation("\n🍽️ Testing Restaurant Booking Workflow...");
        
        var conversationId = "test-restaurant-" + Guid.NewGuid().ToString();
        
        // 第一步：用户表达意图
        var intentResult = await _routingService.RouteToAgent(conversationId, "I want to book a table at Italian Restaurant", "intent-recognizer");
        _logger.LogInformation($"Intent Recognition: {intentResult.Content}");
        
        // 验证状态
        var states = await _stateManager.GetConversationStates(conversationId);
        Assert.Equal("book_restaurant", states["intent"]?.ToString());
        
        // 第二步：提供日期
        var dateResult = await _routingService.RouteToAgent(conversationId, "For tomorrow", "restaurant-booking-agent");
        _logger.LogInformation($"Date Response: {dateResult.Content}");
        
        states = await _stateManager.GetConversationStates(conversationId);
        Assert.Equal("tomorrow", states["date"]?.ToString());
        
        // 第三步：提供时间
        var timeResult = await _routingService.RouteToAgent(conversationId, "At 7:00 PM", "restaurant-booking-agent");
        _logger.LogInformation($"Time Response: {timeResult.Content}");
        
        states = await _stateManager.GetConversationStates(conversationId);
        Assert.Equal("7:00 PM", states["time"]?.ToString());
        
        // 第四步：提供人数
        var peopleResult = await _routingService.RouteToAgent(conversationId, "For 4 people", "restaurant-booking-agent");
        _logger.LogInformation($"People Response: {peopleResult.Content}");
        
        states = await _stateManager.GetConversationStates(conversationId);
        Assert.Equal("4", states["number_of_people"]?.ToString());
        
        // 第五步：特殊要求
        var specialResult = await _routingService.RouteToAgent(conversationId, "We need a vegetarian option", "restaurant-booking-agent");
        _logger.LogInformation($"Special Requests Response: {specialResult.Content}");
        
        // 验证最终预订
        Assert.Contains("reservation confirmed", specialResult.Content.ToLower());
        
        _logger.LogInformation("✅ Restaurant booking workflow test passed!");
    }

    private async Task TestWeatherQueryWorkflow()
    {
        _logger.LogInformation("\n🌤️ Testing Weather Query Workflow...");
        
        var conversationId = "test-weather-" + Guid.NewGuid().ToString();
        
        // 第一步：用户表达意图
        var intentResult = await _routingService.RouteToAgent(conversationId, "What's the weather like?", "intent-recognizer");
        _logger.LogInformation($"Intent Recognition: {intentResult.Content}");
        
        // 验证状态
        var states = await _stateManager.GetConversationStates(conversationId);
        Assert.Equal("query_weather", states["intent"]?.ToString());
        
        // 第二步：提供地点
        var locationResult = await _routingService.RouteToAgent(conversationId, "In San Francisco", "weather-query-agent");
        _logger.LogInformation($"Location Response: {locationResult.Content}");
        
        // 验证最终天气信息
        Assert.Contains("temperature", locationResult.Content.ToLower());
        Assert.Contains("san francisco", locationResult.Content.ToLower());
        
        _logger.LogInformation("✅ Weather query workflow test passed!");
    }

    private async Task TestMultiTurnConversation()
    {
        _logger.LogInformation("\n🔄 Testing Multi-Turn Conversation...");
        
        var conversationId = "test-multiturn-" + Guid.NewGuid().ToString();
        
        // 第一轮：披萨订单
        await _routingService.RouteToAgent(conversationId, "I want to order pizza", "intent-recognizer");
        await _routingService.RouteToAgent(conversationId, "Large with cheese and pepperoni", "pizza-order-agent");
        await _routingService.RouteToAgent(conversationId, "123 Main Street", "pizza-order-agent");
        
        // 第二轮：天气查询（不同的意图）
        var weatherIntent = await _routingService.RouteToAgent(conversationId, "What's the weather in Boston?", "intent-recognizer");
        _logger.LogInformation($"New Intent Recognition: {weatherIntent.Content}");
        
        // 验证意图切换
        var states = await _stateManager.GetConversationStates(conversationId);
        Assert.Equal("query_weather", states["intent"]?.ToString());
        
        // 验证历史记录
        var history = await _stateManager.GetConversationHistory(conversationId);
        Assert.True(history.Count > 0);
        
        _logger.LogInformation("✅ Multi-turn conversation test passed!");
    }

    private async Task TestSlotFillingWithMissingInformation()
    {
        _logger.LogInformation("\n❓ Testing Slot Filling with Missing Information...");
        
        var conversationId = "test-missing-" + Guid.NewGuid().ToString();
        
        // 用户只提供部分信息
        await _routingService.RouteToAgent(conversationId, "I want pizza", "intent-recognizer");
        var partialResult = await _routingService.RouteToAgent(conversationId, "Large pizza", "pizza-order-agent");
        
        // 验证追问
        Assert.Contains("toppings", partialResult.Content.ToLower());
        _logger.LogInformation($"Missing Toppings Follow-up: {partialResult.Content}");
        
        // 继续提供缺失信息
        var toppingsResult = await _routingService.RouteToAgent(conversationId, "Just cheese", "pizza-order-agent");
        Assert.Contains("address", toppingsResult.Content.ToLower());
        _logger.LogInformation($"Missing Address Follow-up: {toppingsResult.Content}");
        
        _logger.LogInformation("✅ Slot filling with missing information test passed!");
    }
}

// 简单的断言辅助类
public static class Assert
{
    public static void Equal(string expected, string actual)
    {
        if (expected != actual)
            throw new Exception($"Expected: {expected}, Actual: {actual}");
    }
    
    public static void Contains(string expected, string actual)
    {
        if (!actual.Contains(expected))
            throw new Exception($"Expected '{actual}' to contain '{expected}'");
    }
    
    public static void True(bool condition)
    {
        if (!condition)
            throw new Exception("Expected condition to be true");
    }
}

// 扩展路由服务接口 - 直接使用主命名空间中的接口
// public interface IIntentRoutingService : IntentSlotDemoPlugin.IIntentRoutingService
// {
// }

// 扩展对话状态管理器接口 - 直接使用主命名空间中的接口  
// public interface IExtendedConversationStateManager : IntentSlotDemoPlugin.IExtendedConversationStateManager
// {
// }