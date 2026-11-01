using System;
using System.Collections.Generic;
using System.Linq;

namespace StorageNetwork.Trading
{
    internal sealed class TradingWeeklyArticle
    {
        public string Title, Body;
        public string Topic, Subject, Column, Wording;
        public int VisitId = -1;
    }
    internal sealed class TradingWeeklyReport
    {
        public int Number;
        public double Cycle;
        public bool Read;
        public List<TradingWeeklyArticle> Articles = new List<TradingWeeklyArticle>();
    }
    internal sealed class TradingArrivalPlan
    {
        public double ExpectedCycle;
        public TradingSupplier Visitor;
        public int WorldId = -1;
        public double LaunchCycle;
        public string DestinationName;
        public string RouteKey;
    }
    internal sealed partial class TradingMarket
    {
        public List<TradingWeeklyReport> WeeklyReports = new List<TradingWeeklyReport>();
        public int LastBulletinWeek = -1;
        public TradingArrivalPlan UpcomingVisit;

        // Evaluate the saved announcement, never rewrite historical report text.
        public bool IsWeeklyArticleOutdated(TradingWeeklyArticle article, double cycle, double? publicationCycle = null)
        {
            if (article == null || double.IsNaN(cycle) || double.IsInfinity(cycle)) return false;
            string topic = article.Topic ?? "";
            // Use the exact saved itinerary before rounded, player-facing times.
            if (FleetEnabled && topic.StartsWith("arrival:", StringComparison.Ordinal))
                return !Voyages.Any(v => v.Visitor != null && !v.Outbound && !v.WaitingForDestination &&
                    topic == "arrival:" + v.Visitor.Id + ":" + v.WorldId + ":" +
                        v.Start.ToString("R", System.Globalization.CultureInfo.InvariantCulture) && v.Arrival > cycle);
            foreach (var part in TradingText.Capture(article.Body))
            {
                string key = part.Key ?? "";
                int timeIndex = key.Contains("ARRIVAL_PLAN") ? 3 :
                    key.Contains("ARRIVAL_NAMED") ? 0 : key.Contains("WEEKLY_DEPARTURE") ? 1 : -1;
                if (timeIndex >= 0 && part.Arguments.Length > timeIndex &&
                    double.TryParse(part.Arguments[timeIndex], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out double announced))
                {
                    if (cycle >= announced - 1) return true;
                }
            }
            if (topic.StartsWith("departure:", StringComparison.Ordinal) || topic.StartsWith("newcomer:", StringComparison.Ordinal))
            {
                if (int.TryParse(topic.Substring(topic.IndexOf(':') + 1), out int id))
                    return !Suppliers.Any(s => s.Id == id && s.Arrival <= cycle && s.Departure > cycle);
            }
            if ((article.Column == "procurement" || article.Column == "cargo" || article.Column == "route") && article.Subject != null)
                return !Suppliers.Any(s => WeeklySubject(s) == article.Subject && s.Arrival <= cycle && s.Departure > cycle &&
                    (article.VisitId < 0 || s.Id == article.VisitId) && (!publicationCycle.HasValue || s.Arrival <= publicationCycle.Value));
            return false;
        }

        private static string WeeklyText(string key, params string[] args) =>
            TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.WEEKLY_" + key, args);

        public bool UpdateWeeklyReports(double cycle, IReadOnlyList<TradingGood> catalog,
            IReadOnlyList<TradingIdentityTemplate> templates)
        {
            if (double.IsNaN(cycle) || double.IsInfinity(cycle) || cycle < 0 ||
                (Suppliers.Count == 0 && UpcomingVisit?.Visitor == null)) return false;
            WeeklyReports = WeeklyReports ?? new List<TradingWeeklyReport>();
            TradingWeeklyReport previous = WeeklyReports.LastOrDefault();
            // Count seven full cycles from publication, never from a calendar bucket.
            if (previous != null && cycle < previous.Cycle + 7) return false;
            int week = previous?.Number ?? 0;
            var live = Suppliers.Where(s => s.Departure > cycle).ToList();
            if (live.Count == 0 && UpcomingVisit?.Visitor == null) return false;
            // Reserve the next visitor's identity, not a slot or a visit duration.
            // Refresh consumes this exact visitor when the next departure occurs.
            if (!FleetEnabled && live.Count > 0 && (UpcomingVisit?.Visitor == null || UpcomingVisit.Visitor.Id != NextId))
            {
                double arrival = live.Min(s => s.Departure);
                var random = new Random(NextId * 7919);
                var visitor = new TradingSupplier { Id = NextId, Specialty = ChooseSpecialty(NextId, catalog),
                    Arrival = arrival, Departure = arrival, BuyLimit = random.Next(20, 81) * 1000m,
                    SellLimit = random.Next(20, 81) * 1000m };
                TradingCharacters.Assign(visitor, Suppliers, arrival);
                if (AssignMerchantForVisit(visitor, cycle, catalog))
                {
                    EnsureIdentity(visitor, templates);
                    TradingPersonas.Ensure(visitor);
                    UpcomingVisit = new TradingArrivalPlan { ExpectedCycle = arrival, Visitor = visitor };
                }
                else UpcomingVisit = null;
            }
            var report = new TradingWeeklyReport { Number = week + 1, Cycle = cycle };
            report.Articles = SelectWeeklyArticles(BuildWeeklyCandidates(live, catalog, cycle, week), week);
            WeeklyReports.Add(report);
            if (WeeklyReports.Count > 16) WeeklyReports.RemoveRange(0, WeeklyReports.Count - 16);
            LastBulletinWeek = week;
            return true;
        }

    }
}
