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

    public List<string> CaptureItemIds()
    {
        var ids = new List<string>(_items.Count);
        foreach (var item in _items)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.ItemId))
                throw new InvalidOperationException("Item no inventário sem ItemId; o jogo não foi salvo.");
            ids.Add(item.ItemId);
        }
        return ids;
    }

    public void RestoreItemIds(List<string> ids)
    {
        if (ids == null) throw new InvalidOperationException("Lista de itens ausente no save.");

        var catalog = new Dictionary<string, ItemSO>(StringComparer.Ordinal);
        foreach (var item in Resources.FindObjectsOfTypeAll<ItemSO>())
        {
            if (item == null || string.IsNullOrWhiteSpace(item.ItemId)) continue;
            if (catalog.TryGetValue(item.ItemId, out var existing) && existing != item)
                throw new InvalidOperationException($"ItemId duplicado: {item.ItemId}");
            catalog[item.ItemId] = item;
        }

        var restored = new List<ItemSO>(ids.Count);
        foreach (var id in ids)
        {
            if (string.IsNullOrWhiteSpace(id) || !catalog.TryGetValue(id, out var item))
                throw new InvalidOperationException($"Item do save não encontrado: {id}");
            restored.Add(item);
        }

        foreach (var item in _items) OnItemRemoved?.Invoke(item);
        _items.Clear();
        foreach (var item in restored)
        {
            _items.Add(item);
            OnItemAdded?.Invoke(item);
        }
    }
}
