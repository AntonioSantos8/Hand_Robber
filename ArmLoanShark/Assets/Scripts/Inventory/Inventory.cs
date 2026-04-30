using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Inventário do jogador. Armazena itens de puzzle.
/// Simples e extensível — não tem limite de slots por padrão.
/// </summary>
public class Inventory : MonoBehaviour
{
    // ── Singleton ─────────────────────────────────────────────────────────────
    public static Inventory Instance { get; private set; }

    // ── State ─────────────────────────────────────────────────────────────────
    private readonly List<ItemSO> _items = new();

    /// <summary>Lista somente-leitura dos itens atuais.</summary>
    public IReadOnlyList<ItemSO> Items => _items;

    // ── Events ────────────────────────────────────────────────────────────────
    public event Action<ItemSO> OnItemAdded;
    public event Action<ItemSO> OnItemRemoved;

    // ── Unity lifecycle ───────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void AddItem(ItemSO item)
    {
        if (item == null) return;
        _items.Add(item);
        OnItemAdded?.Invoke(item);
        Debug.Log($"[Inventory] Item adicionado: {item.DisplayName}");
    }

    public bool RemoveItem(ItemSO item)
    {
        if (!_items.Remove(item)) return false;
        OnItemRemoved?.Invoke(item);
        return true;
    }

    public bool RemoveItemById(string itemId)
    {
        var item = _items.Find(i => i.ItemId == itemId);
        return item != null && RemoveItem(item);
    }

    public bool HasItem(string itemId)
        => _items.Exists(i => i.ItemId == itemId);

    public bool HasItem(ItemSO item)
        => _items.Contains(item);

    public ItemSO GetItem(string itemId)
        => _items.Find(i => i.ItemId == itemId);

    public void Clear() => _items.Clear();
}
