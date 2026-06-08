using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MarsBase.Diplomacy;
using MarsBase.Resources;

namespace MarsBase.UI
{
    public class DiplomacyPanel : MonoBehaviour
    {
        [Header("UI元素")]
        public GameObject panel;
        public Button closeButton;

        [Header("派系列表")]
        public Transform factionListContainer;
        public GameObject factionItemPrefab;

        [Header("派系详情")]
        public GameObject factionDetailPanel;
        public Text factionNameText;
        public Text factionDescriptionText;
        public Text factionTypeText;
        public Text relationText;
        public Image relationBar;
        public Text tradeBonusText;
        public Text militaryText;
        public Text economicText;
        public Text techLevelText;

        [Header("事件列表")]
        public Transform eventListContainer;
        public GameObject eventItemPrefab;
        public Text eventCountText;

        private List<FactionItemUI> factionItems = new List<FactionItemUI>();
        private List<EventItemUI> eventItems = new List<EventItemUI>();
        private Faction selectedFaction;

        private void Start()
        {
            InitializePanel();
            SubscribeToEvents();
            RefreshPanel();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void Update()
        {
            UpdateEventTimers();
        }

        private void InitializePanel()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Hide);
            }

            CreateFactionItems();
        }

        private void SubscribeToEvents()
        {
            if (DiplomacyManager.Instance != null)
            {
                DiplomacyManager.Instance.OnRelationChanged += HandleRelationChanged;
                DiplomacyManager.Instance.OnEventStarted += HandleEventStarted;
                DiplomacyManager.Instance.OnEventCompleted += HandleEventCompleted;
                DiplomacyManager.Instance.OnFactionDiscovered += HandleFactionDiscovered;
            }
        }

        private void UnsubscribeFromEvents()
        {
            if (DiplomacyManager.Instance != null)
            {
                DiplomacyManager.Instance.OnRelationChanged -= HandleRelationChanged;
                DiplomacyManager.Instance.OnEventStarted -= HandleEventStarted;
                DiplomacyManager.Instance.OnEventCompleted -= HandleEventCompleted;
                DiplomacyManager.Instance.OnFactionDiscovered -= HandleFactionDiscovered;
            }
        }

        private void CreateFactionItems()
        {
            if (factionListContainer == null || factionItemPrefab == null) return;

            foreach (Transform child in factionListContainer)
            {
                Destroy(child.gameObject);
            }
            factionItems.Clear();

            if (DiplomacyManager.Instance == null) return;

            List<Faction> factions = DiplomacyManager.Instance.GetDiscoveredFactions();
            foreach (Faction faction in factions)
            {
                GameObject itemObj = Instantiate(factionItemPrefab, factionListContainer);
                FactionItemUI itemUI = itemObj.GetComponent<FactionItemUI>();
                if (itemUI != null)
                {
                    itemUI.Initialize(faction, SelectFaction);
                    factionItems.Add(itemUI);
                }
            }

            if (factions.Count > 0)
            {
                SelectFaction(factions[0]);
            }
        }

        public void Show()
        {
            if (panel != null)
            {
                panel.SetActive(true);
            }
            RefreshPanel();
        }

        public void Hide()
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        public void Toggle()
        {
            if (panel != null && panel.activeSelf)
            {
                Hide();
            }
            else
            {
                Show();
            }
        }

        private void RefreshPanel()
        {
            UpdateFactionList();
            UpdateFactionDetail();
            UpdateEventList();
            UpdateEventCount();
        }

        private void UpdateFactionList()
        {
            foreach (FactionItemUI item in factionItems)
            {
                item?.UpdateDisplay();
            }
        }

        private void UpdateFactionDetail()
        {
            if (selectedFaction == null || factionDetailPanel == null) return;

            if (factionNameText != null)
            {
                factionNameText.text = selectedFaction.name;
            }

            if (factionDescriptionText != null)
            {
                factionDescriptionText.text = selectedFaction.description;
            }

            if (factionTypeText != null)
            {
                factionTypeText.text = GetFactionTypeName(selectedFaction.factionType);
            }

            if (relationText != null && DiplomacyManager.Instance != null)
            {
                float relation = DiplomacyManager.Instance.GetRelation(selectedFaction);
                RelationLevel level = RelationUtilities.GetRelationLevel(relation);
                relationText.text = $"{RelationUtilities.GetRelationName(level)} ({relation:F0})";
            }

            if (relationBar != null && DiplomacyManager.Instance != null)
            {
                float relation = DiplomacyManager.Instance.GetRelation(selectedFaction);
                float normalizedRelation = (relation + 100f) / 200f;
                relationBar.fillAmount = normalizedRelation;
                relationBar.color = GetRelationColor(relation);
            }

            if (tradeBonusText != null)
            {
                float tradeMult = DiplomacyManager.Instance != null ?
                    DiplomacyManager.Instance.GetTradeMultiplier(selectedFaction) : 1f;
                tradeBonusText.text = $"贸易加成: {tradeMult:P0}";
            }

            if (militaryText != null)
            {
                militaryText.text = $"军事: {selectedFaction.militaryPower:F0}";
            }

            if (economicText != null)
            {
                economicText.text = $"经济: {selectedFaction.economicPower:F0}";
            }

            if (techLevelText != null)
            {
                techLevelText.text = $"科技等级: {selectedFaction.techLevel}";
            }
        }

        private void UpdateEventList()
        {
            if (eventListContainer == null || eventItemPrefab == null) return;
            if (DiplomacyManager.Instance == null) return;

            List<DiplomacyEvent> activeEvents = DiplomacyManager.Instance.GetActiveEvents();

            foreach (Transform child in eventListContainer)
            {
                Destroy(child.gameObject);
            }
            eventItems.Clear();

            foreach (DiplomacyEvent evt in activeEvents)
            {
                GameObject itemObj = Instantiate(eventItemPrefab, eventListContainer);
                EventItemUI itemUI = itemObj.GetComponent<EventItemUI>();
                if (itemUI != null)
                {
                    itemUI.Initialize(evt, HandleAcceptEvent, HandleRejectEvent);
                    eventItems.Add(itemUI);
                }
            }
        }

        private void UpdateEventCount()
        {
            if (eventCountText == null || DiplomacyManager.Instance == null) return;
            int count = DiplomacyManager.Instance.GetActiveEvents().Count;
            eventCountText.text = $"活跃事件: {count}";
        }

        private void UpdateEventTimers()
        {
            foreach (EventItemUI item in eventItems)
            {
                item?.UpdateTimer();
            }
        }

        private void SelectFaction(Faction faction)
        {
            selectedFaction = faction;

            foreach (FactionItemUI item in factionItems)
            {
                item?.SetSelected(item.Faction == faction);
            }

            UpdateFactionDetail();
        }

        private void HandleAcceptEvent(DiplomacyEvent evt)
        {
            if (DiplomacyManager.Instance == null) return;
            DiplomacyManager.Instance.AcceptEvent(evt);
        }

        private void HandleRejectEvent(DiplomacyEvent evt)
        {
            if (DiplomacyManager.Instance == null) return;
            DiplomacyManager.Instance.RejectEvent(evt);
        }

        private void HandleRelationChanged(Faction faction, float relation)
        {
            foreach (FactionItemUI item in factionItems)
            {
                if (item != null && item.Faction == faction)
                {
                    item.UpdateDisplay();
                    break;
                }
            }

            if (faction == selectedFaction)
            {
                UpdateFactionDetail();
            }
        }

        private void HandleEventStarted(DiplomacyEvent evt)
        {
            UpdateEventList();
            UpdateEventCount();
        }

        private void HandleEventCompleted(DiplomacyEvent evt)
        {
            UpdateEventList();
            UpdateEventCount();
        }

        private void HandleFactionDiscovered(Faction faction)
        {
            CreateFactionItems();
        }

        private string GetFactionTypeName(FactionType type)
        {
            return type switch
            {
                FactionType.Earth => "地球势力",
                FactionType.Corporation => "企业",
                FactionType.Independent => "独立殖民地",
                FactionType.Research => "科研组织",
                FactionType.Military => "军事势力",
                FactionType.Pirate => "海盗",
                _ => "未知"
            };
        }

        private Color GetRelationColor(float relation)
        {
            if (relation >= 80f) return Color.green;
            if (relation >= 40f) return Color.yellow;
            if (relation >= -10f) return new Color(1f, 0.6f, 0f);
            if (relation >= -50f) return new Color(1f, 0.3f, 0f);
            return Color.red;
        }
    }

    public class FactionItemUI : MonoBehaviour
    {
        public Faction Faction { get; private set; }

        [Header("UI元素")]
        public Text nameText;
        public Text relationText;
        public Image relationIcon;
        public Image backgroundImage;

        public Color selectedColor = new Color(0.3f, 0.5f, 0.8f, 0.5f);
        public Color normalColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);

        private System.Action<Faction> onSelected;

        public void Initialize(Faction faction, System.Action<Faction> callback)
        {
            Faction = faction;
            onSelected = callback;

            Button button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }

            UpdateDisplay();
        }

        public void UpdateDisplay()
        {
            if (Faction == null) return;

            if (nameText != null)
            {
                nameText.text = Faction.name;
            }

            if (relationText != null && DiplomacyManager.Instance != null)
            {
                float relation = DiplomacyManager.Instance.GetRelation(Faction);
                RelationLevel level = RelationUtilities.GetRelationLevel(relation);
                relationText.text = RelationUtilities.GetRelationName(level);
            }

            if (relationIcon != null && DiplomacyManager.Instance != null)
            {
                float relation = DiplomacyManager.Instance.GetRelation(Faction);
                relationIcon.color = GetRelationColor(relation);
            }
        }

        public void SetSelected(bool selected)
        {
            if (backgroundImage != null)
            {
                backgroundImage.color = selected ? selectedColor : normalColor;
            }
        }

        private void HandleClick()
        {
            onSelected?.Invoke(Faction);
        }

        private Color GetRelationColor(float relation)
        {
            if (relation >= 80f) return Color.green;
            if (relation >= 40f) return Color.yellow;
            if (relation >= -10f) return new Color(1f, 0.6f, 0f);
            if (relation >= -50f) return new Color(1f, 0.3f, 0f);
            return Color.red;
        }
    }

    public class EventItemUI : MonoBehaviour
    {
        public DiplomacyEvent Event { get; private set; }

        [Header("UI元素")]
        public Text titleText;
        public Text factionText;
        public Text descriptionText;
        public Text timerText;
        public Text rewardText;
        public Button acceptButton;
        public Button rejectButton;

        private System.Action<DiplomacyEvent> onAccept;
        private System.Action<DiplomacyEvent> onReject;

        public void Initialize(DiplomacyEvent evt,
            System.Action<DiplomacyEvent> acceptCallback,
            System.Action<DiplomacyEvent> rejectCallback)
        {
            Event = evt;
            onAccept = acceptCallback;
            onReject = rejectCallback;

            if (acceptButton != null)
            {
                acceptButton.onClick.AddListener(HandleAccept);
            }

            if (rejectButton != null)
            {
                rejectButton.onClick.AddListener(HandleReject);
            }

            UpdateDisplay();
        }

        public void UpdateDisplay()
        {
            if (Event == null) return;

            if (titleText != null)
            {
                titleText.text = Event.title;
            }

            if (factionText != null && Event.faction != null)
            {
                factionText.text = Event.faction.name;
            }

            if (descriptionText != null)
            {
                descriptionText.text = Event.description;
            }

            if (rewardText != null)
            {
                string rewardStr = "";
                switch (Event.eventType)
                {
                    case DiplomacyEventType.Gift:
                        rewardStr = $"获得: {Event.resourceAmount} {Event.resourceType.GetDisplayName()}";
                        break;
                    case DiplomacyEventType.TradeOffer:
                        rewardStr = $"可购买: {Event.resourceAmount} {Event.resourceType.GetDisplayName()}";
                        break;
                    case DiplomacyEventType.Request:
                        rewardStr = $"需要: {Event.resourceAmount} {Event.resourceType.GetDisplayName()}";
                        break;
                    case DiplomacyEventType.Demand:
                        rewardStr = $"要求: {Event.resourceAmount} {Event.resourceType.GetDisplayName()}";
                        break;
                }
                rewardText.text = rewardStr;
            }

            UpdateTimer();
        }

        public void UpdateTimer()
        {
            if (timerText == null || Event == null) return;
            timerText.text = $"剩余: {Mathf.CeilToInt(Event.timeRemaining)}s";
        }

        private void HandleAccept()
        {
            onAccept?.Invoke(Event);
        }

        private void HandleReject()
        {
            onReject?.Invoke(Event);
        }
    }
}
