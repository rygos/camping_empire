using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CampingEmpire.Core
{
    public enum AccountKind
    {
        Bank = 1,
        Cash = 2,
        Receivable = 3,
        Inventory = 4,
        FixedAsset = 5,
        Loan = 6,
        Payable = 7,
        CustomerDeposit = 8,
        Tax = 9,
        TouristTax = 10,
        Equity = 11,
        Revenue = 12,
        Expense = 13
    }

    public enum Tender
    {
        Bank = 1,
        Cash = 2
    }

    public enum LedgerEntryKind
    {
        Opening = 1,
        DepositReceipt = 2,
        DepositRecognition = 3,
        Invoice = 4,
        Payment = 5,
        TouristTaxRemittance = 6,
        TaxRemittance = 7,
        Manual = 8,
        Reversal = 9,
        Settlement = 10
    }

    public enum PeriodKind
    {
        Day = 1,
        Month = 2
    }

    public readonly struct LedgerAccount : IEquatable<LedgerAccount>
    {
        private readonly string costCenter;

        public AccountKind Kind { get; }
        public string CostCenter => string.IsNullOrEmpty(costCenter) ? null : costCenter;

        public LedgerAccount(AccountKind kind, string costCenter)
        {
            if (!Enum.IsDefined(typeof(AccountKind), kind))
                throw new InvalidDataException("Unknown ledger account.");
            if (IsProfit(kind))
            {
                if (!ModIdentity.IsValidId(costCenter))
                    throw new InvalidDataException("Profit accounts require a cost center id.");
            }
            else if (costCenter != null)
            {
                throw new InvalidDataException("Balance sheet accounts cannot carry a cost center.");
            }

            Kind = kind;
            this.costCenter = costCenter ?? string.Empty;
        }

        public static LedgerAccount Bank => new LedgerAccount(AccountKind.Bank, null);
        public static LedgerAccount Cash => new LedgerAccount(AccountKind.Cash, null);
        public static LedgerAccount Receivable => new LedgerAccount(AccountKind.Receivable, null);
        public static LedgerAccount Inventory => new LedgerAccount(AccountKind.Inventory, null);
        public static LedgerAccount FixedAsset => new LedgerAccount(AccountKind.FixedAsset, null);
        public static LedgerAccount Loan => new LedgerAccount(AccountKind.Loan, null);
        public static LedgerAccount Payable => new LedgerAccount(AccountKind.Payable, null);
        public static LedgerAccount CustomerDeposit => new LedgerAccount(AccountKind.CustomerDeposit, null);
        public static LedgerAccount Tax => new LedgerAccount(AccountKind.Tax, null);
        public static LedgerAccount TouristTax => new LedgerAccount(AccountKind.TouristTax, null);
        public static LedgerAccount Equity => new LedgerAccount(AccountKind.Equity, null);
        public static LedgerAccount Revenue(string costCenter) => new LedgerAccount(AccountKind.Revenue, costCenter);
        public static LedgerAccount Expense(string costCenter) => new LedgerAccount(AccountKind.Expense, costCenter);

        public bool Equals(LedgerAccount other) => Kind == other.Kind && string.Equals(costCenter ?? string.Empty, other.costCenter ?? string.Empty, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is LedgerAccount other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return ((int)Kind * 397) ^ StringComparer.Ordinal.GetHashCode(costCenter ?? string.Empty);
            }
        }

        internal string KeyText => costCenter ?? string.Empty;

        internal static bool IsValid(AccountKind kind, string costCenter)
        {
            if (!Enum.IsDefined(typeof(AccountKind), kind))
                return false;
            if (IsProfit(kind))
                return ModIdentity.IsValidId(costCenter);
            return costCenter == null;
        }

        private static bool IsProfit(AccountKind kind) => kind == AccountKind.Revenue || kind == AccountKind.Expense;
    }

    public readonly struct LedgerLine
    {
        public LedgerAccount Account { get; }
        public long AmountCents { get; }

        public LedgerLine(LedgerAccount account, long amountCents)
        {
            if (!LedgerAccount.IsValid(account.Kind, account.CostCenter))
                throw new InvalidDataException("Ledger lines must name an account and a non-zero amount.");
            if (amountCents == 0)
                throw new InvalidDataException("Ledger lines cannot be zero.");

            Account = account;
            AmountCents = amountCents;
        }
    }

    public sealed class LedgerEntry
    {
        public long Id { get; }
        public string EventId { get; }
        public long ElapsedMinutes { get; }
        public LedgerEntryKind Kind { get; }
        public bool IsReversed { get; }
        public IReadOnlyList<LedgerLine> Lines { get; }

        internal LedgerEntry(long id, string eventId, long elapsedMinutes, LedgerEntryKind kind, bool reversed, LedgerLine[] lines)
        {
            Id = id;
            EventId = eventId;
            ElapsedMinutes = elapsedMinutes;
            Kind = kind;
            IsReversed = reversed;
            Lines = Array.AsReadOnly(lines);
        }
    }

    public readonly struct PeriodClose
    {
        public PeriodKind Kind { get; }
        public long ThroughMinute { get; }

        public PeriodClose(PeriodKind kind, long throughMinute)
        {
            Kind = kind;
            ThroughMinute = throughMinute;
        }
    }

    public readonly struct LedgerReconciliation
    {
        public long TrialBalanceCents { get; }
        public long ReceivableCents { get; }
        public long OpenInvoiceCents { get; }
        public long DepositCents { get; }
        public long OpenDepositCents { get; }
        public long TouristTaxCents { get; }
        public long UnremittedTouristTaxCents { get; }
        public long TaxCents { get; }
        public long UnremittedTaxCents { get; }
        public bool Matches { get; }

        public LedgerReconciliation(long trial, long receivable, long openInvoices, long deposits, long openDeposits,
            long touristTax, long unremittedTouristTax, long tax, long unremittedTax, bool matches)
        {
            TrialBalanceCents = trial;
            ReceivableCents = receivable;
            OpenInvoiceCents = openInvoices;
            DepositCents = deposits;
            OpenDepositCents = openDeposits;
            TouristTaxCents = touristTax;
            UnremittedTouristTaxCents = unremittedTouristTax;
            TaxCents = tax;
            UnremittedTaxCents = unremittedTax;
            Matches = matches;
        }
    }

    public static class MoneyMath
    {
        public static long TaxCents(long netCents, int rateBasisPoints)
        {
            if (rateBasisPoints < 0 || rateBasisPoints > 10_000)
                throw new InvalidDataException("Tax rate basis points must be between 0 and 10000.");
            return ScaleBasisPoints(netCents, rateBasisPoints);
        }

        public static long ScaleBasisPoints(long amount, int basisPoints)
        {
            if (basisPoints < 0 || basisPoints > 10_000)
                throw new InvalidDataException("Basis points must be between 0 and 10000.");
            return ScaleTenThousandths(amount, basisPoints);
        }

        public static long ScaleTenThousandths(long amount, int tenThousandths)
        {
            if (tenThousandths < 0 || tenThousandths > 1_000_000)
                throw new InvalidDataException("Scale factor must be between 0 and 1000000 ten-thousandths.");
            if (amount == long.MinValue)
                throw new InvalidDataException("Ledger amount overflows.");

            long magnitude = amount < 0 ? -amount : amount;
            try
            {
                long scaled = checked(magnitude * tenThousandths + 5_000) / 10_000;
                return amount < 0 ? checked(-scaled) : scaled;
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException("Ledger amount overflows.", error);
            }
        }

        public static long ScalePerThousand(long quantity, long unitCents)
        {
            if (quantity < 0 || unitCents < 0)
                throw new InvalidDataException("Meter quantities and unit prices cannot be negative.");
            try
            {
                return checked(quantity * unitCents + 500) / 1_000;
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException("Ledger amount overflows.", error);
            }
        }
    }

    /// <summary>Double-entry journal. Cash and documents move only through balanced entries.</summary>
    public sealed class Ledger
    {
        public const int MaximumLines = 8;
        public const int MaximumEntries = 65536;
        private static readonly Regex EventPattern = new Regex(@"\A[a-z0-9][a-z0-9._:-]{0,63}\z", RegexOptions.CultureInvariant);
        private static readonly TimeSpan EndOfDay = new TimeSpan(23, 59, 0);

        private readonly List<StoredEntry> entries = new List<StoredEntry>();
        private readonly Dictionary<string, StoredEntry> events = new Dictionary<string, StoredEntry>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> balances = new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly Dictionary<string, InvoiceBook> invoices = new Dictionary<string, InvoiceBook>(StringComparer.Ordinal);
        private readonly Dictionary<string, DepositBook> deposits = new Dictionary<string, DepositBook>(StringComparer.Ordinal);
        private readonly List<PeriodClose> closes = new List<PeriodClose>();
        private long nextEntryId = 1;
        private long closedThrough = -1;
        private long unremittedTax;
        private long unremittedTouristTax;
        private DateTime nextOpenDay;
        private DateTime nextMonth;

        public DateTime Epoch { get; }
        public long BankCents => Balance(LedgerAccount.Bank);

        private Ledger(DateTime epoch)
        {
            Epoch = epoch;
            nextOpenDay = epoch.Date;
            nextMonth = new DateTime(epoch.Year, epoch.Month, 1);
        }

        public static Ledger Open(OpenedCareer career)
        {
            if (career == null)
                throw new ArgumentNullException(nameof(career));

            var ledger = new Ledger(career.Scenario.Epoch);
            ledger.Commit("opening:bank", 0, LedgerEntryKind.Opening, string.Empty, career.BankCents, Tender.Bank, new[]
            {
                new LedgerLine(LedgerAccount.Bank, career.BankCents),
                new LedgerLine(LedgerAccount.Equity, checked(-career.BankCents))
            }, () => { });
            return ledger;
        }

        public long Balance(LedgerAccount account)
        {
            if (!LedgerAccount.IsValid(account.Kind, account.CostCenter))
                throw new InvalidDataException("Unknown ledger account.");
            return balances.TryGetValue(Key(account), out long value) ? value : 0;
        }

        public IReadOnlyList<LedgerEntry> Entries
        {
            get
            {
                var copy = new LedgerEntry[entries.Count];
                for (int i = 0; i < entries.Count; i++)
                    copy[i] = entries[i].ToPublic();
                return Array.AsReadOnly(copy);
            }
        }

        public IReadOnlyList<PeriodClose> Closes => Array.AsReadOnly(closes.ToArray());

        public string Hash => ComputeHash();

        public void ReceiveDeposit(string eventId, long elapsedMinutes, long amountCents)
        {
            RequireFreshEvent(eventId);
            RequirePositive(amountCents);
            var book = new DepositBook { Received = amountCents, Remaining = amountCents };
            Commit(eventId, elapsedMinutes, LedgerEntryKind.DepositReceipt, eventId, amountCents, Tender.Bank, new[]
            {
                new LedgerLine(LedgerAccount.Bank, amountCents),
                new LedgerLine(LedgerAccount.CustomerDeposit, checked(-amountCents))
            }, () => deposits.Add(eventId, book));
        }

        public void RecognizeDeposit(string eventId, long elapsedMinutes, string depositEventId, long amountCents, string costCenter)
        {
            RequireFreshEvent(eventId);
            RequirePositive(amountCents);
            if (depositEventId == null)
                throw new ArgumentNullException(nameof(depositEventId));
            if (!deposits.TryGetValue(depositEventId, out DepositBook deposit))
                throw new InvalidDataException($"Ledger deposit '{depositEventId}' does not exist.");
            if (amountCents > deposit.Remaining)
                throw new InvalidDataException("Recognition exceeds the open deposit.");

            long remaining = deposit.Remaining - amountCents;
            Commit(eventId, elapsedMinutes, LedgerEntryKind.DepositRecognition, depositEventId, amountCents, Tender.Bank, new[]
            {
                new LedgerLine(LedgerAccount.CustomerDeposit, amountCents),
                new LedgerLine(LedgerAccount.Revenue(costCenter), checked(-amountCents))
            }, () => deposit.Remaining = remaining);
        }

        public void SettleDeposit(string eventId, long elapsedMinutes, string depositEventId, long recognizeCents, long repayCents, long invoiceNetCents, string costCenter)
        {
            RequireFreshEvent(eventId);
            if (recognizeCents < 0 || repayCents < 0 || invoiceNetCents < 0)
                throw new InvalidDataException("Settlement amounts cannot be negative.");
            if (depositEventId == null)
                throw new ArgumentNullException(nameof(depositEventId));
            if (!deposits.TryGetValue(depositEventId, out DepositBook deposit))
                throw new InvalidDataException($"Ledger deposit '{depositEventId}' does not exist.");

            long applied;
            long revenueCents;
            try
            {
                applied = checked(recognizeCents + repayCents);
                revenueCents = checked(recognizeCents + invoiceNetCents);
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException("Ledger amount overflows.", error);
            }

            if (applied <= 0 || applied > deposit.Remaining)
                throw new InvalidDataException("Settlement does not match the open deposit.");

            var lines = new List<LedgerLine> { new LedgerLine(LedgerAccount.CustomerDeposit, applied) };
            if (repayCents != 0)
                lines.Add(new LedgerLine(LedgerAccount.Bank, checked(-repayCents)));
            if (invoiceNetCents != 0)
                lines.Add(new LedgerLine(LedgerAccount.Receivable, invoiceNetCents));
            if (revenueCents != 0)
                lines.Add(new LedgerLine(LedgerAccount.Revenue(costCenter), checked(-revenueCents)));

            long remaining = deposit.Remaining - applied;
            InvoiceBook invoice = invoiceNetCents == 0 ? null : new InvoiceBook
            {
                Gross = invoiceNetCents,
                Tax = 0,
                TouristTax = 0,
                Remaining = invoiceNetCents
            };
            Commit(eventId, elapsedMinutes, LedgerEntryKind.Settlement, depositEventId, applied, Tender.Bank, lines.ToArray(), () =>
            {
                deposit.Remaining = remaining;
                if (invoice != null)
                    invoices.Add(eventId, invoice);
            });
        }

        public void IssueInvoice(string eventId, long elapsedMinutes, string costCenter, long netCents, long taxCents, long touristTaxCents)
        {
            RequireFreshEvent(eventId);
            if (netCents < 0 || taxCents < 0 || touristTaxCents < 0)
                throw new InvalidDataException("Invoice amounts cannot be negative.");
            _ = LedgerAccount.Revenue(costCenter);

            long gross;
            long taxPool;
            long touristPool;
            try
            {
                gross = checked(netCents + taxCents + touristTaxCents);
                taxPool = checked(unremittedTax + taxCents);
                touristPool = checked(unremittedTouristTax + touristTaxCents);
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException("Ledger amount overflows.", error);
            }

            if (gross <= 0)
                throw new InvalidDataException("Invoice amount must be positive.");
            var lines = new List<LedgerLine> { new LedgerLine(LedgerAccount.Receivable, gross) };
            if (netCents != 0)
                lines.Add(new LedgerLine(LedgerAccount.Revenue(costCenter), checked(-netCents)));
            if (taxCents != 0)
                lines.Add(new LedgerLine(LedgerAccount.Tax, checked(-taxCents)));
            if (touristTaxCents != 0)
                lines.Add(new LedgerLine(LedgerAccount.TouristTax, checked(-touristTaxCents)));

            var book = new InvoiceBook
            {
                Gross = gross,
                Tax = taxCents,
                TouristTax = touristTaxCents,
                Remaining = gross
            };
            Commit(eventId, elapsedMinutes, LedgerEntryKind.Invoice, eventId, gross, Tender.Bank, lines.ToArray(), () =>
            {
                invoices.Add(eventId, book);
                unremittedTax = taxPool;
                unremittedTouristTax = touristPool;
            });
        }

        public void PayInvoice(string eventId, long elapsedMinutes, string invoiceEventId, long amountCents, Tender tender)
        {
            RequireFreshEvent(eventId);
            RequirePositive(amountCents);
            if (!Enum.IsDefined(typeof(Tender), tender))
                throw new InvalidDataException("Unknown payment tender.");
            if (invoiceEventId == null)
                throw new ArgumentNullException(nameof(invoiceEventId));
            if (!invoices.TryGetValue(invoiceEventId, out InvoiceBook invoice))
                throw new InvalidDataException($"Ledger invoice '{invoiceEventId}' does not exist.");
            if (amountCents > invoice.Remaining)
                throw new InvalidDataException("Payment exceeds the open invoice.");

            long remaining = invoice.Remaining - amountCents;
            LedgerAccount tenderAccount = tender == Tender.Cash ? LedgerAccount.Cash : LedgerAccount.Bank;
            Commit(eventId, elapsedMinutes, LedgerEntryKind.Payment, invoiceEventId, amountCents, tender, new[]
            {
                new LedgerLine(tenderAccount, amountCents),
                new LedgerLine(LedgerAccount.Receivable, checked(-amountCents))
            }, () => invoice.Remaining = remaining);
        }

        public void RemitTouristTax(string eventId, long elapsedMinutes, long amountCents) =>
            Remit(eventId, elapsedMinutes, amountCents, LedgerEntryKind.TouristTaxRemittance, LedgerAccount.TouristTax, true);

        public void RemitTax(string eventId, long elapsedMinutes, long amountCents) =>
            Remit(eventId, elapsedMinutes, amountCents, LedgerEntryKind.TaxRemittance, LedgerAccount.Tax, false);

        public void Post(string eventId, long elapsedMinutes, IReadOnlyList<LedgerLine> lines)
        {
            RequireFreshEvent(eventId);
            LedgerLine[] copy = CopyLines(lines);
            foreach (LedgerLine line in copy)
            {
                if (IsDocumentAccount(line.Account.Kind))
                    throw new InvalidDataException("That account moves only through ledger documents.");
            }

            Commit(eventId, elapsedMinutes, LedgerEntryKind.Manual, string.Empty, 0, Tender.Bank, copy, () => { });
        }

        public void Refund(string eventId, long elapsedMinutes, string originalEventId)
        {
            RequireFreshEvent(eventId);
            if (originalEventId == null)
                throw new ArgumentNullException(nameof(originalEventId));
            if (!events.TryGetValue(originalEventId, out StoredEntry original))
                throw new InvalidDataException($"Ledger event '{originalEventId}' does not exist.");
            if (original.Kind == LedgerEntryKind.Opening)
                throw new InvalidDataException("The opening entry cannot be reversed.");
            if (original.Kind == LedgerEntryKind.Reversal || original.Reversed)
                throw new InvalidDataException("That ledger entry is already reversed.");

            var lines = new LedgerLine[original.Lines.Length];
            for (int i = 0; i < lines.Length; i++)
                lines[i] = new LedgerLine(original.Lines[i].Account, checked(-original.Lines[i].AmountCents));

            Action undo = PrepareReversal(original);
            Commit(eventId, elapsedMinutes, LedgerEntryKind.Reversal, original.EventId, original.Amount, original.Tender, lines, () =>
            {
                undo();
                original.Reversed = true;
            });
        }

        public LedgerReconciliation Reconcile()
        {
            var trial = BigInteger.Zero;
            foreach (long value in balances.Values)
                trial += value;

            long openInvoices = 0;
            foreach (InvoiceBook invoice in invoices.Values)
                openInvoices = checked(openInvoices + invoice.Remaining);
            long openDeposits = 0;
            foreach (DepositBook deposit in deposits.Values)
                openDeposits = checked(openDeposits + deposit.Remaining);

            long receivable = Balance(LedgerAccount.Receivable);
            long depositLiability = Balance(LedgerAccount.CustomerDeposit);
            long tourist = Balance(LedgerAccount.TouristTax);
            long tax = Balance(LedgerAccount.Tax);
            bool matches = trial == BigInteger.Zero
                && receivable == openInvoices
                && depositLiability + openDeposits == 0
                && tourist + unremittedTouristTax == 0
                && tax + unremittedTax == 0;
            long trialCents = trial >= long.MinValue && trial <= long.MaxValue ? (long)trial : long.MaxValue;
            return new LedgerReconciliation(trialCents, receivable, openInvoices, depositLiability, openDeposits,
                tourist, unremittedTouristTax, tax, unremittedTax, matches);
        }

        public void CloseDay(long elapsedMinutes)
        {
            DateTime stamp = Stamp(elapsedMinutes);
            if (stamp.TimeOfDay != EndOfDay)
                throw new InvalidDataException("A day closes at its last minute.");
            if (stamp.Date != nextOpenDay)
                throw new InvalidDataException("Ledger days close in calendar order.");

            LedgerReconciliation report = Reconcile();
            if (!report.Matches)
                throw new InvalidDataException("Ledger subledger does not reconcile.");

            DateTime following = nextOpenDay.AddDays(1);
            closes.Add(new PeriodClose(PeriodKind.Day, elapsedMinutes));
            nextOpenDay = following;
            closedThrough = elapsedMinutes;
        }

        public void CloseMonth(long elapsedMinutes)
        {
            DateTime stamp = Stamp(elapsedMinutes);
            DateTime monthStart = new DateTime(stamp.Year, stamp.Month, 1);
            int days = DateTime.DaysInMonth(stamp.Year, stamp.Month);
            if (stamp.Date != monthStart.AddDays(days - 1) || stamp.TimeOfDay != EndOfDay)
                throw new InvalidDataException("A month closes at its last minute.");
            if (elapsedMinutes != closedThrough || nextOpenDay != monthStart.AddDays(days))
                throw new InvalidDataException("Ledger month closes after its last day.");
            if (nextMonth != monthStart)
                throw new InvalidDataException("Ledger months close in calendar order.");

            LedgerReconciliation report = Reconcile();
            if (!report.Matches)
                throw new InvalidDataException("Ledger subledger does not reconcile.");

            DateTime following = nextMonth.AddMonths(1);
            closes.Add(new PeriodClose(PeriodKind.Month, elapsedMinutes));
            nextMonth = following;
        }

        private void Remit(string eventId, long elapsedMinutes, long amountCents, LedgerEntryKind kind, LedgerAccount liability, bool tourist)
        {
            RequireFreshEvent(eventId);
            RequirePositive(amountCents);
            long pool = tourist ? unremittedTouristTax : unremittedTax;
            if (amountCents > pool)
                throw new InvalidDataException(tourist
                    ? "Remittance exceeds the open tourist tax."
                    : "Remittance exceeds the open tax.");

            long next = pool - amountCents;
            Commit(eventId, elapsedMinutes, kind, string.Empty, amountCents, Tender.Bank, new[]
            {
                new LedgerLine(liability, amountCents),
                new LedgerLine(LedgerAccount.Bank, checked(-amountCents))
            }, () =>
            {
                if (tourist)
                    unremittedTouristTax = next;
                else
                    unremittedTax = next;
            });
        }

        private Action PrepareReversal(StoredEntry original)
        {
            switch (original.Kind)
            {
                case LedgerEntryKind.DepositReceipt:
                    DepositBook receipt = deposits[original.EventId];
                    if (receipt.Remaining != receipt.Received)
                        throw new InvalidDataException("Deposit has been recognized and cannot be reversed.");
                    return () => deposits.Remove(original.EventId);
                case LedgerEntryKind.DepositRecognition:
                    DepositBook deposit = deposits[original.SubjectId];
                    long depositRemaining = checked(deposit.Remaining + original.Amount);
                    if (depositRemaining > deposit.Received)
                        throw new InvalidDataException("Deposit reversal exceeds the received amount.");
                    return () => deposit.Remaining = depositRemaining;
                case LedgerEntryKind.Invoice:
                    InvoiceBook invoice = invoices[original.EventId];
                    if (invoice.Remaining != invoice.Gross)
                        throw new InvalidDataException("Invoice has payments and cannot be reversed.");
                    if (invoice.Tax > unremittedTax || invoice.TouristTax > unremittedTouristTax)
                        throw new InvalidDataException("Invoice tax has been remitted and cannot be reversed.");
                    long nextTax = unremittedTax - invoice.Tax;
                    long nextTourist = unremittedTouristTax - invoice.TouristTax;
                    return () =>
                    {
                        invoices.Remove(original.EventId);
                        unremittedTax = nextTax;
                        unremittedTouristTax = nextTourist;
                    };
                case LedgerEntryKind.Payment:
                    InvoiceBook paid = invoices[original.SubjectId];
                    long restored = checked(paid.Remaining + original.Amount);
                    if (restored > paid.Gross)
                        throw new InvalidDataException("Payment reversal exceeds the invoice.");
                    return () => paid.Remaining = restored;
                case LedgerEntryKind.TouristTaxRemittance:
                    long touristPool = checked(unremittedTouristTax + original.Amount);
                    return () => unremittedTouristTax = touristPool;
                case LedgerEntryKind.TaxRemittance:
                    long taxPool = checked(unremittedTax + original.Amount);
                    return () => unremittedTax = taxPool;
                case LedgerEntryKind.Manual:
                    return () => { };
                case LedgerEntryKind.Settlement:
                    DepositBook settled = deposits[original.SubjectId];
                    long closed = 0;
                    foreach (LedgerLine line in original.Lines)
                    {
                        if (line.Account.Kind == AccountKind.CustomerDeposit)
                            closed = line.AmountCents;
                    }

                    if (closed <= 0)
                        throw new InvalidDataException("Settlement reversal does not match the deposit.");
                    long settledRemaining = checked(settled.Remaining + closed);
                    if (settledRemaining > settled.Received)
                        throw new InvalidDataException("Deposit reversal exceeds the received amount.");

                    bool removeInvoice = invoices.TryGetValue(original.EventId, out InvoiceBook settledInvoice);
                    if (removeInvoice)
                    {
                        if (settledInvoice.Remaining != settledInvoice.Gross)
                            throw new InvalidDataException("Invoice has payments and cannot be reversed.");
                        if (settledInvoice.Tax != 0 || settledInvoice.TouristTax != 0
                            || settledInvoice.Tax > unremittedTax || settledInvoice.TouristTax > unremittedTouristTax)
                            throw new InvalidDataException("Invoice tax has been remitted and cannot be reversed.");
                    }

                    return () =>
                    {
                        settled.Remaining = settledRemaining;
                        if (removeInvoice)
                            invoices.Remove(original.EventId);
                    };
                default:
                    throw new InvalidDataException("That ledger entry is already reversed.");
            }
        }

        private void Commit(string eventId, long elapsedMinutes, LedgerEntryKind kind, string subjectId, long amount, Tender tender,
            LedgerLine[] lines, Action applyBooks)
        {
            if (eventId == null)
                throw new ArgumentNullException(nameof(eventId));
            if (!EventPattern.IsMatch(eventId))
                throw new InvalidDataException("Ledger event ids must use lowercase letters, digits, '.', '_', ':' or '-'.");
            if (events.ContainsKey(eventId))
                throw new InvalidDataException($"Ledger event '{eventId}' already exists.");
            if (entries.Count == MaximumEntries)
                throw new InvalidDataException("Ledger exceeds the entry limit.");

            RequireOpenMinute(elapsedMinutes);
            ValidateLines(lines);
            Dictionary<string, long> projected = Project(lines);
            applyBooks();

            var stored = new StoredEntry
            {
                Id = nextEntryId,
                EventId = eventId,
                Minute = elapsedMinutes,
                Kind = kind,
                SubjectId = subjectId ?? string.Empty,
                Amount = amount,
                Tender = tender,
                Lines = lines,
                Reversed = false
            };
            nextEntryId = checked(nextEntryId + 1);
            entries.Add(stored);
            events.Add(eventId, stored);
            balances.Clear();
            foreach (KeyValuePair<string, long> pair in projected)
                balances.Add(pair.Key, pair.Value);
        }

        private void RequireOpenMinute(long elapsedMinutes)
        {
            Stamp(elapsedMinutes);
            if (elapsedMinutes <= closedThrough)
                throw new InvalidDataException("That ledger minute is already closed.");
        }

        private DateTime Stamp(long elapsedMinutes)
        {
            try
            {
                return new SimClock(Epoch, elapsedMinutes).CalendarTime;
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException("Ledger minute is outside the scenario calendar.", error);
            }
        }

        private void RequireFreshEvent(string eventId)
        {
            if (eventId == null)
                throw new ArgumentNullException(nameof(eventId));
            if (!EventPattern.IsMatch(eventId))
                throw new InvalidDataException("Ledger event ids must use lowercase letters, digits, '.', '_', ':' or '-'.");
            if (events.ContainsKey(eventId))
                throw new InvalidDataException($"Ledger event '{eventId}' already exists.");
        }

        private static void RequirePositive(long amountCents)
        {
            if (amountCents <= 0)
                throw new InvalidDataException("Ledger amounts must be positive.");
        }

        private static LedgerLine[] CopyLines(IReadOnlyList<LedgerLine> lines)
        {
            if (lines == null)
                throw new ArgumentNullException(nameof(lines));

            var copy = new LedgerLine[lines.Count];
            for (int i = 0; i < lines.Count; i++)
                copy[i] = lines[i];
            return copy;
        }

        private static void ValidateLines(LedgerLine[] lines)
        {
            if (lines.Length < 2 || lines.Length > MaximumLines)
                throw new InvalidDataException(lines.Length > MaximumLines
                    ? "Ledger entry exceeds the line limit."
                    : "Ledger entry needs at least two lines.");

            var seen = new HashSet<string>(StringComparer.Ordinal);
            long sum = 0;
            foreach (LedgerLine line in lines)
            {
                if (line.AmountCents == 0 || !LedgerAccount.IsValid(line.Account.Kind, line.Account.CostCenter))
                    throw new InvalidDataException("Ledger lines must name an account and a non-zero amount.");
                if (!seen.Add(Key(line.Account)))
                    throw new InvalidDataException("Ledger entry repeats an account.");
                try
                {
                    sum = checked(sum + line.AmountCents);
                }
                catch (OverflowException error)
                {
                    throw new InvalidDataException("Ledger amount overflows.", error);
                }
            }

            if (sum != 0)
                throw new InvalidDataException("Ledger entry must balance to zero.");
        }

        private Dictionary<string, long> Project(LedgerLine[] lines)
        {
            var next = new Dictionary<string, long>(balances, StringComparer.Ordinal);
            foreach (LedgerLine line in lines)
            {
                string key = Key(line.Account);
                long current = next.TryGetValue(key, out long value) ? value : 0;
                long updated;
                try
                {
                    updated = checked(current + line.AmountCents);
                }
                catch (OverflowException error)
                {
                    throw new InvalidDataException("Ledger amount overflows.", error);
                }

                if (IsDebitNormal(line.Account.Kind))
                {
                    if (updated < 0)
                        throw new InvalidDataException("Ledger balance cannot be negative.");
                }
                else if (updated > 0)
                {
                    throw new InvalidDataException("Ledger credit balance cannot turn debit.");
                }

                next[key] = updated;
            }

            return next;
        }

        private string ComputeHash()
        {
            using var data = new MemoryStream();
            using var writer = new BinaryWriter(data);
            writer.Write("CampingEmpire.Ledger");
            writer.Write(Epoch.Ticks);
            writer.Write(entries.Count);
            foreach (StoredEntry entry in entries)
            {
                writer.Write(entry.Id);
                writer.Write(entry.EventId);
                writer.Write(entry.Minute);
                writer.Write((int)entry.Kind);
                writer.Write(entry.SubjectId);
                writer.Write(entry.Amount);
                writer.Write((int)entry.Tender);
                writer.Write(entry.Reversed);
                writer.Write(entry.Lines.Length);
                foreach (LedgerLine line in entry.Lines)
                {
                    writer.Write((int)line.Account.Kind);
                    writer.Write(line.Account.CostCenter ?? string.Empty);
                    writer.Write(line.AmountCents);
                }
            }

            writer.Write(closes.Count);
            foreach (PeriodClose close in closes)
            {
                writer.Write((int)close.Kind);
                writer.Write(close.ThroughMinute);
            }

            writer.Flush();
            data.Position = 0;
            using var sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(data)).Replace("-", string.Empty).ToLowerInvariant();
        }

        private static bool IsDebitNormal(AccountKind kind) =>
            kind == AccountKind.Bank || kind == AccountKind.Cash || kind == AccountKind.Receivable
            || kind == AccountKind.Inventory || kind == AccountKind.FixedAsset || kind == AccountKind.Expense;

        private static bool IsDocumentAccount(AccountKind kind) =>
            kind == AccountKind.Receivable || kind == AccountKind.CustomerDeposit || kind == AccountKind.TouristTax
            || kind == AccountKind.Tax || kind == AccountKind.Equity;

        private static string Key(LedgerAccount account) => ((int)account.Kind).ToString() + "\n" + (account.CostCenter ?? string.Empty);

        private sealed class InvoiceBook
        {
            public long Gross;
            public long Tax;
            public long TouristTax;
            public long Remaining;
        }

        private sealed class DepositBook
        {
            public long Received;
            public long Remaining;
        }

        private sealed class StoredEntry
        {
            public long Id;
            public string EventId;
            public long Minute;
            public LedgerEntryKind Kind;
            public string SubjectId;
            public long Amount;
            public Tender Tender;
            public LedgerLine[] Lines;
            public bool Reversed;

            public LedgerEntry ToPublic()
            {
                var copy = new LedgerLine[Lines.Length];
                Array.Copy(Lines, copy, Lines.Length);
                return new LedgerEntry(Id, EventId, Minute, Kind, Reversed, copy);
            }
        }
    }
}
