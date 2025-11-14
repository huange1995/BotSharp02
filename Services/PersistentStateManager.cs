using BotSharp.Plugin.IntentSlotDemo;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;

namespace BotSharp.Plugin.IntentSlotDemo.Services;

public class PersistentConversationStateManager : IConversationStateManager, IExtendedConversationStateManager
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<PersistentConversationStateManager> _logger;
    
    public PersistentConversationStateManager(IMemoryCache cache, ILogger<PersistentConversationStateManager> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public Task<Dictionary<string, object>> GetConversationStates(string conversationId)
    {
        var cacheKey = $"conversation_states_{conversationId}";
        
        if (!_cache.TryGetValue(cacheKey, out Dictionary<string, object> states))
        {
            states = new Dictionary<string, object>();
            _cache.Set(cacheKey, states, TimeSpan.FromHours(24)); // 24小时过期
            
            _logger.LogInformation($"Created new conversation state for conversation: {conversationId}");
        }
        
        return Task.FromResult(states);
    }

    public async Task SetConversationState(string conversationId, string key, object value)
    {
        var states = await GetConversationStates(conversationId);
        states[key] = value;
        
        var cacheKey = $"conversation_states_{conversationId}";
        _cache.Set(cacheKey, states, TimeSpan.FromHours(24));
        
        _logger.LogInformation($"Set conversation state: {conversationId}.{key} = {value}");
    }

    public async Task ClearConversationState(string conversationId, string key)
    {
        var states = await GetConversationStates(conversationId);
        if (states.ContainsKey(key))
        {
            states.Remove(key);
            
            var cacheKey = $"conversation_states_{conversationId}";
            _cache.Set(cacheKey, states, TimeSpan.FromHours(24));
            
            _logger.LogInformation($"Cleared conversation state: {conversationId}.{key}");
        }
    }

    public async Task ClearAllConversationStates(string conversationId)
    {
        var cacheKey = $"conversation_states_{conversationId}";
        _cache.Remove(cacheKey);
        
        _logger.LogInformation($"Cleared all conversation states for: {conversationId}");
    }

    public async Task<Dictionary<string, object>> GetConversationHistory(string conversationId)
    {
        var cacheKey = $"conversation_history_{conversationId}";
        
        if (!_cache.TryGetValue(cacheKey, out Dictionary<string, object> history))
        {
            history = new Dictionary<string, object>();
            _cache.Set(cacheKey, history, TimeSpan.FromHours(24));
        }
        
        return history;
    }

    public async Task AddToConversationHistory(string conversationId, string role, string content, string? agentId = null)
    {
        var history = await GetConversationHistory(conversationId);
        
        var message = new
        {
            role = role,
            content = content,
            agentId = agentId,
            timestamp = DateTime.UtcNow
        };
        
        if (!history.ContainsKey("messages"))
        {
            history["messages"] = new List<object>();
        }
        
        var messages = (List<object>)history["messages"];
        messages.Add(message);
        
        var cacheKey = $"conversation_history_{conversationId}";
        _cache.Set(cacheKey, history, TimeSpan.FromHours(24));
        
        _logger.LogInformation($"Added message to conversation history: {conversationId} - {role}: {content}");
    }

    public async Task<List<Dictionary<string, object>>> GetRecentConversationContext(string conversationId, int messageCount = 5)
    {
        var history = await GetConversationHistory(conversationId);
        
        if (!history.ContainsKey("messages"))
        {
            return new List<Dictionary<string, object>>();
        }
        
        var messages = (List<object>)history["messages"];
        var recentMessages = messages
            .Cast<Dictionary<string, object>>()
            .OrderByDescending(m => (DateTime)m["timestamp"])
            .Take(messageCount)
            .Reverse()
            .ToList();
        
        return recentMessages;
    }
}

// 扩展接口
public interface IConversationStateManager
{
    Task<Dictionary<string, object>> GetConversationStates(string conversationId);
    Task SetConversationState(string conversationId, string key, object value);
    Task ClearConversationState(string conversationId, string key);
}

// 扩展接口，提供额外的状态管理功能
public interface IExtendedConversationStateManager : IConversationStateManager
{
    Task ClearAllConversationStates(string conversationId);
    Task<Dictionary<string, object>> GetConversationHistory(string conversationId);
    Task AddToConversationHistory(string conversationId, string role, string content, string? agentId = null);
    Task<List<Dictionary<string, object>>> GetRecentConversationContext(string conversationId, int messageCount = 5);
}
