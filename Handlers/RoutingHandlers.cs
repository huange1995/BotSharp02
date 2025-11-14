using BotSharp.Abstraction.Routing;
using BotSharp.Plugin.IntentSlotDemo;
using Microsoft.Extensions.DependencyInjection;

namespace BotSharp.Plugin.IntentSlotDemo.Handlers;

// 披萨订单路由处理器
public class PizzaOrderRoutingHandler : IRoutingHandler
{
    public string Name => "order_pizza";
    public string Description => "Handle pizza ordering with slot filling";

    public async Task<RoleDialogModel> Handle(Abstraction.Routing.IRoutingService routing, FunctionCallFromLlm inst)
    {
        var result = new RoleDialogModel("assistant", "I'll help you order a pizza. Let me gather the necessary information.")
        {
            CurrentAgentId = "pizza-order-agent",
            FunctionName = "order_pizza"
        };
        
        return await Task.FromResult(result);
    }
}

// 餐厅预订路由处理器
public class RestaurantBookingRoutingHandler : IRoutingHandler
{
    public string Name => "book_restaurant";
    public string Description => "Handle restaurant booking with slot filling";

    public async Task<RoleDialogModel> Handle(Abstraction.Routing.IRoutingService routing, FunctionCallFromLlm inst)
    {
        var result = new RoleDialogModel("assistant", "I'll help you book a restaurant table. Let me gather the reservation details.")
        {
            CurrentAgentId = "restaurant-booking-agent",
            FunctionName = "book_restaurant"
        };
        
        return await Task.FromResult(result);
    }
}

// 天气查询路由处理器
public class WeatherQueryRoutingHandler : IRoutingHandler
{
    public string Name => "query_weather";
    public string Description => "Handle weather queries with slot filling";

    public async Task<RoleDialogModel> Handle(Abstraction.Routing.IRoutingService routing, FunctionCallFromLlm inst)
    {
        var result = new RoleDialogModel("assistant", "I'll help you check the weather. What location are you interested in?")
        {
            CurrentAgentId = "weather-query-agent",
            FunctionName = "query_weather"
        };
        
        return await Task.FromResult(result);
    }
}