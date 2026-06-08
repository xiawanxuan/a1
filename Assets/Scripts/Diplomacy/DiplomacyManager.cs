using System.Collections.Generic;
using UnityEngine;
using MarsBase.Resources;

namespace MarsBase.Diplomacy
{
    public class DiplomacyManager : MonoBehaviour
    {
        public static DiplomacyManager Instance { get; private set; }

        [Header("外交设置")]
        public float relationDecayRate = 0.1f;
        public float eventCheckInterval = 60f;
        public float baseEventChance = 0.3f;

        private List<Faction> factions = new List<Faction>();
        private Dictionary<Faction, float> relations = new Dictionary<Faction, float>();
        private List<DiplomacyEvent> activeEvents = new List<DiplomacyEvent>();
        private List<DiplomacyEvent> eventHistory = new List<DiplomacyEvent>();

        private float eventCheckTimer = 0f;

        public System.Action<Faction, float> OnRelationChanged;
        public System.Action<DiplomacyEvent> OnEventStarted;
        public System.Action<DiplomacyEvent> OnEventCompleted;
        public System.Action<Faction> OnFactionDiscovered;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeFactions();
        }

        private void OnDestroy()
        {
            OnRelationChanged = null;
            OnEventStarted = null;
            OnEventCompleted = null;
            OnFactionDiscovered = null;

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (Core.GameManager.Instance != null && Core.GameManager.Instance.IsPaused)
                return;

            UpdateRelations();
            UpdateEvents();
            CheckForRandomEvents();
        }

        private void InitializeFactions()
        {
            Faction earthColony = new Faction
            {
                id = "earth_colony",
                name = "地球殖民地联盟",
                description = "来自地球的联合殖民势力，资源丰富但距离遥远。",
                factionType = FactionType.Earth,
                isDiscovered = true,
                baseRelation = 50f,
                tradeBonus = 1f,
                militaryPower = 100f,
                economicPower = 100f,
                techLevel = 3,
                preferredResources = new List<ResourceType> { ResourceType.RareEarth, ResourceType.Electronics },
                surplusResources = new List<ResourceType> { ResourceType.Food, ResourceType.BuildingMaterials }
            };
            factions.Add(earthColony);
            relations[earthColony] = 50f;

            Faction marsCorp = new Faction
            {
                id = "mars_corp",
                name = "火星公司",
                description = "大型私营企业，在火星拥有大量采矿设施。",
                factionType = FactionType.Corporation,
                isDiscovered = true,
                baseRelation = 30f,
                tradeBonus = 1.2f,
                militaryPower = 30f,
                economicPower = 80f,
                techLevel = 2,
                preferredResources = new List<ResourceType> { ResourceType.IronOre, ResourceType.CopperOre },
                surplusResources = new List<ResourceType> { ResourceType.IronIngot, ResourceType.CopperIngot }
            };
            factions.Add(marsCorp);
            relations[marsCorp] = 30f;

            Faction independentColony = new Faction
            {
                id = "independent_colony",
                name = "自由殖民地",
                description = "独立的小型殖民地联合体，重视科技发展。",
                factionType = FactionType.Independent,
                isDiscovered = false,
                baseRelation = 20f,
                tradeBonus = 0.9f,
                militaryPower = 15f,
                economicPower = 40f,
                techLevel = 4,
                preferredResources = new List<ResourceType> { ResourceType.Food, ResourceType.Water },
                surplusResources = new List<ResourceType> { ResourceType.Electronics, ResourceType.Glass }
            };
            factions.Add(independentColony);
            relations[independentColony] = 20f;

            Faction phobosStation = new Faction
            {
                id = "phobos_station",
                name = "火卫一空间站",
                description = "位于火卫一的科研空间站，掌握先进航天技术。",
                factionType = FactionType.Research,
                isDiscovered = false,
                baseRelation = 10f,
                tradeBonus = 1.1f,
                militaryPower = 10f,
                economicPower = 30f,
                techLevel = 5,
                preferredResources = new List<ResourceType> { ResourceType.RareEarth },
                surplusResources = new List<ResourceType> { ResourceType.Electronics }
            };
            factions.Add(phobosStation);
            relations[phobosStation] = 10f;
        }

        private void UpdateRelations()
        {
            float deltaTime = Time.deltaTime;

            foreach (Faction faction in factions)
            {
                if (!faction.isDiscovered) continue;

                float currentRelation = relations[faction];
                float targetRelation = faction.baseRelation;

                if (Mathf.Abs(currentRelation - targetRelation) > 0.01f)
                {
                    float newRelation = Mathf.Lerp(currentRelation, targetRelation, relationDecayRate * deltaTime * 0.01f);
                    relations[faction] = newRelation;
                    OnRelationChanged?.Invoke(faction, newRelation);
                }
            }
        }

        private void UpdateEvents()
        {
            for (int i = activeEvents.Count - 1; i >= 0; i--)
            {
                DiplomacyEvent evt = activeEvents[i];
                evt.timeRemaining -= Time.deltaTime;

                if (evt.timeRemaining <= 0f)
                {
                    CompleteEvent(evt);
                    activeEvents.RemoveAt(i);
                }
            }
        }

        private void CheckForRandomEvents()
        {
            eventCheckTimer += Time.deltaTime;
            if (eventCheckTimer < eventCheckInterval) return;
            eventCheckTimer = 0f;

            if (Random.value > baseEventChance) return;

            List<Faction> discoveredFactions = factions.FindAll(f => f.isDiscovered);
            if (discoveredFactions.Count == 0) return;

            Faction randomFaction = discoveredFactions[Random.Range(0, discoveredFactions.Count)];
            TriggerRandomEvent(randomFaction);
        }

        private void TriggerRandomEvent(Faction faction)
        {
            float relation = GetRelation(faction);
            DiplomacyEventType eventType;

            if (relation > 70f)
            {
                eventType = Random.value < 0.6f ? DiplomacyEventType.Gift : DiplomacyEventType.TradeOffer;
            }
            else if (relation > 30f)
            {
                eventType = Random.value < 0.5f ? DiplomacyEventType.TradeOffer : DiplomacyEventType.Request;
            }
            else
            {
                eventType = Random.value < 0.5f ? DiplomacyEventType.Request : DiplomacyEventType.Demand;
            }

            DiplomacyEvent newEvent = GenerateEvent(faction, eventType);
            StartEvent(newEvent);
        }

        private DiplomacyEvent GenerateEvent(Faction faction, DiplomacyEventType type)
        {
            DiplomacyEvent evt = new DiplomacyEvent
            {
                id = System.Guid.NewGuid().ToString(),
                faction = faction,
                eventType = type,
                timeRemaining = 120f,
                title = GetEventTitle(type),
                description = GetEventDescription(type, faction),
                isCompleted = false
            };

            switch (type)
            {
                case DiplomacyEventType.Gift:
                    evt.resourceType = GetRandomResource();
                    evt.resourceAmount = Random.Range(20, 100);
                    evt.relationChange = Random.Range(5, 15);
                    break;
                case DiplomacyEventType.TradeOffer:
                    evt.resourceType = GetRandomResource();
                    evt.resourceAmount = Random.Range(10, 50);
                    evt.priceModifier = Random.Range(0.7f, 0.9f);
                    evt.relationChange = Random.Range(2, 8);
                    break;
                case DiplomacyEventType.Request:
                    evt.resourceType = GetRandomResource();
                    evt.resourceAmount = Random.Range(10, 30);
                    evt.relationChange = Random.Range(5, 15);
                    break;
                case DiplomacyEventType.Demand:
                    evt.resourceType = GetRandomResource();
                    evt.resourceAmount = Random.Range(20, 50);
                    evt.relationChange = Random.Range(-10, -5);
                    break;
            }

            return evt;
        }

        private ResourceType GetRandomResource()
        {
            ResourceType[] resources = {
                ResourceType.IronOre, ResourceType.CopperOre, ResourceType.Silica,
                ResourceType.IronIngot, ResourceType.CopperIngot, ResourceType.Glass,
                ResourceType.Water, ResourceType.Food, ResourceType.Electronics,
                ResourceType.BuildingMaterials
            };
            return resources[Random.Range(0, resources.Length)];
        }

        private string GetEventTitle(DiplomacyEventType type)
        {
            return type switch
            {
                DiplomacyEventType.Gift => "礼物",
                DiplomacyEventType.TradeOffer => "贸易提议",
                DiplomacyEventType.Request => "物资请求",
                DiplomacyEventType.Demand => "资源索取",
                DiplomacyEventType.AllianceProposal => "结盟提议",
                DiplomacyEventType.Threat => "军事威胁",
                _ => "外交事件"
            };
        }

        private string GetEventDescription(DiplomacyEventType type, Faction faction)
        {
            return type switch
            {
                DiplomacyEventType.Gift => $"{faction.name}向你赠送了一批物资，作为友好的表示。",
                DiplomacyEventType.TradeOffer => $"{faction.name}提出了一项优惠的贸易方案。",
                DiplomacyEventType.Request => $"{faction.name}请求你提供一些急需的物资。",
                DiplomacyEventType.Demand => $"{faction.name}要求你交付资源，否则关系将恶化。",
                DiplomacyEventType.AllianceProposal => $"{faction.name}提议与你建立正式联盟。",
                DiplomacyEventType.Threat => $"{faction.name}发出了军事威胁。",
                _ => $"来自{faction.name}的外交事件。"
            };
        }

        public void StartEvent(DiplomacyEvent evt)
        {
            activeEvents.Add(evt);
            OnEventStarted?.Invoke(evt);
        }

        public void CompleteEvent(DiplomacyEvent evt)
        {
            evt.isCompleted = true;
            eventHistory.Add(evt);
            OnEventCompleted?.Invoke(evt);
        }

        public bool AcceptEvent(DiplomacyEvent evt)
        {
            if (evt == null || !activeEvents.Contains(evt)) return false;
            if (ResourceManager.Instance == null) return false;

            switch (evt.eventType)
            {
                case DiplomacyEventType.Gift:
                    ResourceManager.Instance.AddResource(evt.resourceType, evt.resourceAmount);
                    ChangeRelation(evt.faction, evt.relationChange);
                    break;
                case DiplomacyEventType.TradeOffer:
                    float cost = Trade.TradeManager.Instance != null ?
                        Trade.TradeManager.Instance.GetCurrentPrice(evt.resourceType, true) * evt.resourceAmount * evt.priceModifier :
                        evt.resourceAmount * 10f * evt.priceModifier;
                    if (ResourceManager.Instance.HasResource(ResourceType.Credits, cost))
                    {
                        ResourceManager.Instance.SpendResource(ResourceType.Credits, cost);
                        ResourceManager.Instance.AddResource(evt.resourceType, evt.resourceAmount);
                        ChangeRelation(evt.faction, evt.relationChange);
                    }
                    else
                    {
                        return false;
                    }
                    break;
                case DiplomacyEventType.Request:
                    if (ResourceManager.Instance.HasResource(evt.resourceType, evt.resourceAmount))
                    {
                        ResourceManager.Instance.SpendResource(evt.resourceType, evt.resourceAmount);
                        ChangeRelation(evt.faction, evt.relationChange);
                    }
                    else
                    {
                        return false;
                    }
                    break;
                case DiplomacyEventType.Demand:
                    if (ResourceManager.Instance.HasResource(evt.resourceType, evt.resourceAmount))
                    {
                        ResourceManager.Instance.SpendResource(evt.resourceType, evt.resourceAmount);
                    }
                    else
                    {
                        ChangeRelation(evt.faction, evt.relationChange);
                    }
                    break;
            }

            activeEvents.Remove(evt);
            CompleteEvent(evt);
            return true;
        }

        public bool RejectEvent(DiplomacyEvent evt)
        {
            if (evt == null || !activeEvents.Contains(evt)) return false;

            switch (evt.eventType)
            {
                case DiplomacyEventType.Gift:
                    ChangeRelation(evt.faction, -5);
                    break;
                case DiplomacyEventType.TradeOffer:
                    ChangeRelation(evt.faction, -2);
                    break;
                case DiplomacyEventType.Request:
                    ChangeRelation(evt.faction, -10);
                    break;
                case DiplomacyEventType.Demand:
                    ChangeRelation(evt.faction, -20);
                    break;
            }

            activeEvents.Remove(evt);
            CompleteEvent(evt);
            return true;
        }

        public void ChangeRelation(Faction faction, float amount)
        {
            if (!relations.ContainsKey(faction)) return;

            float newRelation = Mathf.Clamp(relations[faction] + amount, -100f, 100f);
            relations[faction] = newRelation;
            OnRelationChanged?.Invoke(faction, newRelation);
        }

        public float GetRelation(Faction faction)
        {
            relations.TryGetValue(faction, out float relation);
            return relation;
        }

        public float GetTradeMultiplier(Faction faction)
        {
            float relation = GetRelation(faction);
            float relationBonus = 1f + (relation / 100f) * 0.3f;
            return faction.tradeBonus * relationBonus;
        }

        public List<Faction> GetAllFactions()
        {
            return new List<Faction>(factions);
        }

        public List<Faction> GetDiscoveredFactions()
        {
            return factions.FindAll(f => f.isDiscovered);
        }

        public List<DiplomacyEvent> GetActiveEvents()
        {
            return new List<DiplomacyEvent>(activeEvents);
        }

        public List<DiplomacyEvent> GetEventHistory()
        {
            return new List<DiplomacyEvent>(eventHistory);
        }

        public void DiscoverFaction(Faction faction)
        {
            if (faction == null || faction.isDiscovered) return;
            faction.isDiscovered = true;
            OnFactionDiscovered?.Invoke(faction);
        }

        public Faction GetFactionById(string id)
        {
            return factions.Find(f => f.id == id);
        }
    }

    public class Faction
    {
        public string id;
        public string name;
        public string description;
        public FactionType factionType;
        public bool isDiscovered;
        public float baseRelation;
        public float tradeBonus;
        public float militaryPower;
        public float economicPower;
        public int techLevel;
        public List<ResourceType> preferredResources = new List<ResourceType>();
        public List<ResourceType> surplusResources = new List<ResourceType>();
    }

    public class DiplomacyEvent
    {
        public string id;
        public Faction faction;
        public DiplomacyEventType eventType;
        public string title;
        public string description;
        public float timeRemaining;
        public bool isCompleted;
        public ResourceType resourceType;
        public int resourceAmount;
        public float priceModifier = 1f;
        public float relationChange;
    }

    public enum FactionType
    {
        Earth,
        Corporation,
        Independent,
        Research,
        Military,
        Pirate
    }

    public enum DiplomacyEventType
    {
        Gift,
        TradeOffer,
        Request,
        Demand,
        AllianceProposal,
        Threat
    }

    public enum RelationLevel
    {
        Hostile,
        Unfriendly,
        Neutral,
        Friendly,
        Allied
    }

    public static class RelationUtilities
    {
        public static RelationLevel GetRelationLevel(float relationValue)
        {
            return relationValue switch
            {
                >= 80f => RelationLevel.Allied,
                >= 40f => RelationLevel.Friendly,
                >= -10f => RelationLevel.Neutral,
                >= -50f => RelationLevel.Unfriendly,
                _ => RelationLevel.Hostile
            };
        }

        public static string GetRelationName(RelationLevel level)
        {
            return level switch
            {
                RelationLevel.Allied => "同盟",
                RelationLevel.Friendly => "友好",
                RelationLevel.Neutral => "中立",
                RelationLevel.Unfriendly => "敌对",
                RelationLevel.Hostile => "战争",
                _ => "未知"
            };
        }
    }
}
