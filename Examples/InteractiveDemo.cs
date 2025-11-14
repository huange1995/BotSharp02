using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using BotSharp.Plugin.IntentSlotDemo;
using BotSharp.Plugin.IntentSlotDemo.Services;
using BotSharp.Plugin.IntentSlotDemo.Handlers;
using BotSharp.Plugin.IntentSlotDemo.Tests;
using System.Collections.Generic;

namespace BotSharp.Plugin.IntentSlotDemo.Examples;

public class InteractiveDemo
{
    private readonly IIntentRoutingService _routingService;
    private readonly Services.IExtendedConversationStateManager _stateManager;
    private readonly ILogger<InteractiveDemo> _logger;

    public InteractiveDemo(
        IIntentRoutingService routingService,
        Services.IExtendedConversationStateManager stateManager,
        ILogger<InteractiveDemo> logger)
    {
        _routingService = routingService;
        _stateManager = stateManager;
        _logger = logger;
    }

    public async Task RunInteractiveDemo()
    {
        Console.WriteLine("🤖 BotSharp Intent Recognition & Slot Filling Demo");
        Console.WriteLine(new string('=', 60));
        Console.WriteLine("Available commands:");
        Console.WriteLine("- 'pizza': Start pizza ordering workflow");
        Console.WriteLine("- 'restaurant': Start restaurant booking workflow");
        Console.WriteLine("- 'weather': Start weather query workflow");
        Console.WriteLine("- 'test': Run automated tests");
        Console.WriteLine("- 'quit': Exit the demo");
        Console.WriteLine(new string('=', 60));

        var conversationId = Guid.NewGuid().ToString();
        var currentAgent = "intent-recognizer";

        while (true)
        {
            Console.Write("\n👤 You: ");
            var userInput = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(userInput))
                continue;

            if (userInput.ToLower() == "quit")
                break;

            if (userInput.ToLower() == "test")
            {
                await RunTests();
                continue;
            }

            try
            {
                // 记录用户消息到历史
                await _stateManager.AddToConversationHistory(conversationId, "user", userInput, currentAgent);

                // 路由用户消息
                var response = await _routingService.RouteToAgent(conversationId, userInput, currentAgent);
                
                // 更新当前Agent
                currentAgent = response.CurrentAgentId;

                // 记录助手响应到历史
                await _stateManager.AddToConversationHistory(conversationId, "assistant", response.Content, currentAgent);

                // 显示响应
                Console.WriteLine($"🤖 Assistant: {response.Content}");

                // 显示当前状态（调试用）
                await DisplayCurrentState(conversationId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error: {ex.Message}");
                _logger.LogError(ex, "Error processing user input: {UserInput}", userInput);
            }
        }

        Console.WriteLine("\n👋 Thank you for using the demo! Goodbye!");
    }

    private async Task DisplayCurrentState(string conversationId)
    {
        var states = await _stateManager.GetConversationStates(conversationId);
        
        if (states.Count > 0)
        {
            Console.WriteLine("\n📊 Current State:");
            foreach (var state in states)
            {
                if (state.Key != "intent" && state.Key != "conversation_history")
                {
                    Console.WriteLine($"  - {state.Key}: {state.Value}");
                }
            }
        }
    }

    private async Task RunTests()
    {
        Console.WriteLine("\n🧪 Running Automated Tests...");
        
        try
        {
            var tests = new IntentSlotDemoTests(_routingService, _stateManager, 
                new SlotFillingService(_stateManager, null), 
                new Logger<IntentSlotDemoTests>(new LoggerFactory()));
            
            await tests.RunAllTests();
            Console.WriteLine("✅ All tests passed!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Test failed: {ex.Message}");
        }
    }
}