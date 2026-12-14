using System;
using System.Collections.Generic;
using System.IO;
using CampingEmpire.Core;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class LedgerTests
    {
        private static readonly DateTime Epoch = new DateTime(1, 4, 1);

        [Test]
        public void OpeningCashStaysAtTheBankEntry()
        {
            Ledger first = Open(100, 7);
            Ledger sameBank = Open(100, 11);
            Ledger otherBank = Open(250, 7);
            string hash = first.Hash;

            Ledger again = Open(100, 7);
            again.ReceiveDeposit("deposit:later", 10, 1_000);

            LedgerEntry opening = first.Entries[0];
            Assert.That(first.BankCents, Is.EqualTo(100));
            Assert.That(first.Balance(LedgerAccount.Equity), Is.EqualTo(-100));
            Assert.That(first.Entries, Has.Count.EqualTo(1));
            Assert.That(opening.EventId, Is.EqualTo("opening:bank"));
            Assert.That(opening.Kind, Is.EqualTo(LedgerEntryKind.Opening));
            Assert.That(opening.IsReversed, Is.False);
            Assert.That(opening.Lines[0].AmountCents, Is.EqualTo(100));
            Assert.That(opening.Lines[1].Account.Kind, Is.EqualTo(AccountKind.Equity));
            Assert.That(opening.Lines[1].AmountCents, Is.EqualTo(-100));
            Assert.That(sameBank.Hash, Is.EqualTo(hash));
            Assert.That(otherBank.Hash, Is.Not.EqualTo(hash));
            Assert.That(first.BankCents, Is.EqualTo(100));
            Assert.That(first.Hash, Is.EqualTo(hash));
            Assert.That(first.Entries, Has.Count.EqualTo(1));
            AssertBalanced(first);
        }

        [Test]
        public void DepositInvoiceAndPaymentExamplesBalance()
        {
            Ledger ledger = Open(100, 1);
            ledger.ReceiveDeposit("deposit:stay", 1, 10_000);
            ledger.RecognizeDeposit("recognize:stay", 2, "deposit:stay", 10_000, "stay");
            Assert.That(ledger.BankCents, Is.EqualTo(10_100));
            Assert.That(ledger.Balance(LedgerAccount.CustomerDeposit), Is.EqualTo(0));
            Assert.That(ledger.Balance(LedgerAccount.Revenue("stay")), Is.EqualTo(-10_000));

            ledger.IssueInvoice("invoice:stay", 3, "stay", 15_000, 0, 0);
            Assert.That(ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(15_000));
            Assert.That(ledger.Balance(LedgerAccount.Revenue("stay")), Is.EqualTo(-25_000));
            Assert.That(ledger.BankCents, Is.EqualTo(10_100));

            ledger.PayInvoice("pay:part", 4, "invoice:stay", 4_000, Tender.Bank);
            Assert.That(ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(11_000));
            Assert.That(ledger.BankCents, Is.EqualTo(14_100));

            InvalidDataException overpay = Assert.Throws<InvalidDataException>(() =>
                ledger.PayInvoice("pay:rest", 5, "invoice:stay", 11_001, Tender.Bank));
            Assert.That(overpay.Message, Does.Contain("open invoice"));
            Assert.That(ledger.BankCents, Is.EqualTo(14_100));
            Assert.That(ledger.Entries, Has.Count.EqualTo(5));

            ledger.PayInvoice("pay:rest", 5, "invoice:stay", 11_000, Tender.Bank);
            InvalidDataException duplicate = Assert.Throws<InvalidDataException>(() =>
                ledger.PayInvoice("pay:rest", 6, "invoice:stay", 1, Tender.Bank));
            Assert.That(duplicate.Message, Does.Contain("already exists"));

            Assert.That(ledger.BankCents, Is.EqualTo(25_100));
            Assert.That(ledger.Balance(LedgerAccount.Cash), Is.EqualTo(0));
            Assert.That(ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(0));
            Assert.That(ledger.Balance(LedgerAccount.Revenue("stay")), Is.EqualTo(-25_000));
            Assert.That(ledger.Balance(LedgerAccount.Equity), Is.EqualTo(-100));
            Assert.That(ledger.Entries, Has.Count.EqualTo(6));
            AssertBalanced(ledger);
        }

        [Test]
        public void TaxRoundingAndTouristTaxRemittance()
        {
            Assert.That(MoneyMath.TaxCents(10_000, 1_900), Is.EqualTo(1_900));
            Assert.That(MoneyMath.TaxCents(5, 1_900), Is.EqualTo(1));
            Assert.That(MoneyMath.TaxCents(1, 1_900), Is.EqualTo(0));
            Assert.That(MoneyMath.TaxCents(-5, 1_900), Is.EqualTo(-1));
            Assert.That(Assert.Throws<InvalidDataException>(() => MoneyMath.TaxCents(1, 10_001)).Message, Does.Contain("10000"));
            Assert.That(Assert.Throws<InvalidDataException>(() => MoneyMath.TaxCents(long.MaxValue, 10_000)).Message, Does.Contain("overflows"));
            Assert.That(Assert.Throws<InvalidDataException>(() => MoneyMath.TaxCents(long.MinValue, 0)).Message, Does.Contain("overflows"));

            Ledger ledger = Open(100, 3);
            long tax = MoneyMath.TaxCents(10_000, 1_900);
            ledger.IssueInvoice("invoice:tax", 1, "stay", 10_000, tax, 0);
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.IssueInvoice("invoice:bad", 2, "Bad", 0, 0, 200)).Message, Does.Contain("cost center"));
            ledger.IssueInvoice("invoice:tourist", 2, "stay", 0, 0, 200);

            Assert.That(ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(11_900 + 200));
            Assert.That(ledger.Balance(LedgerAccount.Revenue("stay")), Is.EqualTo(-10_000));
            Assert.That(ledger.Balance(LedgerAccount.Tax), Is.EqualTo(-1_900));
            Assert.That(ledger.Balance(LedgerAccount.TouristTax), Is.EqualTo(-200));
            Assert.That(ledger.BankCents, Is.EqualTo(100));

            LedgerReconciliation open = ledger.Reconcile();
            Assert.That(open.UnremittedTaxCents, Is.EqualTo(1_900));
            Assert.That(open.UnremittedTouristTaxCents, Is.EqualTo(200));

            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.RemitTouristTax("remit:too-much", 3, 201)).Message, Does.Contain("tourist tax"));
            InvalidDataException underfunded = Assert.Throws<InvalidDataException>(() => ledger.RemitTouristTax("remit:short", 3, 200));
            Assert.That(underfunded.Message, Does.Contain("cannot be negative"));
            Assert.That(ledger.BankCents, Is.EqualTo(100));
            Assert.That(ledger.Reconcile().UnremittedTouristTaxCents, Is.EqualTo(200));
            Assert.That(ledger.Entries, Has.Count.EqualTo(3));

            ledger.PayInvoice("pay:tax", 4, "invoice:tax", 11_900, Tender.Bank);
            long bankAfterCard = ledger.BankCents;
            ledger.PayInvoice("pay:tourist", 5, "invoice:tourist", 200, Tender.Cash);
            Assert.That(ledger.BankCents, Is.EqualTo(bankAfterCard));
            Assert.That(ledger.Balance(LedgerAccount.Cash), Is.EqualTo(200));
            Assert.That(ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(0));

            ledger.RemitTouristTax("remit:tourist", 6, 200);
            ledger.RemitTax("remit:tax", 7, 1_900);
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.RemitTax("remit:again", 8, 1)).Message, Does.Contain("open tax"));
            Assert.That(ledger.BankCents, Is.EqualTo(100 + 11_900 - 200 - 1_900));
            Assert.That(ledger.Balance(LedgerAccount.Tax), Is.EqualTo(0));
            Assert.That(ledger.Balance(LedgerAccount.TouristTax), Is.EqualTo(0));
            Assert.That(ledger.Balance(LedgerAccount.Revenue("stay")), Is.EqualTo(-10_000));
            Assert.That(ledger.Balance(LedgerAccount.Cash), Is.EqualTo(200));
            AssertBalanced(ledger);
        }

        [Test]
        public void OverflowDuplicateAndUnbalancedPostingsAreRejected()
        {
            Ledger ledger = Open(100, 5);
            string hash = ledger.Hash;
            Assert.That(Reject(ledger, "overdraw", new[]
            {
                new LedgerLine(LedgerAccount.Bank, -200),
                new LedgerLine(LedgerAccount.Expense("grounds"), 200)
            }).Message, Does.Contain("cannot be negative"));
            Assert.That(Reject(ledger, "unbalanced", new[]
            {
                new LedgerLine(LedgerAccount.Bank, 40),
                new LedgerLine(LedgerAccount.Loan, -10)
            }).Message, Does.Contain("balance to zero"));
            Assert.That(Reject(ledger, "duplicate", new[]
            {
                new LedgerLine(LedgerAccount.Bank, 50),
                new LedgerLine(LedgerAccount.Bank, -50)
            }).Message, Does.Contain("repeats an account"));
            Assert.That(Reject(ledger, "too-many", NineLines()).Message, Does.Contain("line limit"));
            Assert.That(Reject(ledger, "overflow", new[]
            {
                new LedgerLine(LedgerAccount.Bank, long.MaxValue - 10),
                new LedgerLine(LedgerAccount.Loan, -(long.MaxValue - 10))
            }).Message, Does.Contain("overflows"));
            Assert.That(Reject(ledger, "loan-debit", new[]
            {
                new LedgerLine(LedgerAccount.Loan, 1),
                new LedgerLine(LedgerAccount.Bank, -1)
            }).Message, Does.Contain("cannot turn debit"));
            Assert.That(Reject(ledger, "manual-receivable", new[]
            {
                new LedgerLine(LedgerAccount.Receivable, 100),
                new LedgerLine(LedgerAccount.Bank, -100)
            }).Message, Does.Contain("ledger documents"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new LedgerLine(LedgerAccount.Bank, 0)).Message, Does.Contain("cannot be zero"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new LedgerAccount(AccountKind.Revenue, null)).Message, Does.Contain("cost center id"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new LedgerAccount(AccountKind.Bank, "stay")).Message, Does.Contain("cannot carry a cost center"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new LedgerAccount((AccountKind)99, null)).Message, Does.Contain("Unknown ledger account"));

            Assert.That(ledger.BankCents, Is.EqualTo(100));
            Assert.That(ledger.Balance(LedgerAccount.Equity), Is.EqualTo(-100));
            Assert.That(ledger.Entries, Has.Count.EqualTo(1));
            Assert.That(ledger.Hash, Is.EqualTo(hash));
            AssertBalanced(ledger);
        }

        [Test]
        public void ReversalsKeepTheOriginalAndRestoreSubledgers()
        {
            Ledger ledger = Open(100, 8);
            ledger.ReceiveDeposit("deposit:hold", 1, 1_000);
            ledger.RecognizeDeposit("recognize:hold", 2, "deposit:hold", 400, "stay");
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.Refund("refund:deposit", 3, "deposit:hold")).Message, Does.Contain("recognized"));
            ledger.Refund("refund:recognition", 3, "recognize:hold");
            Assert.That(ledger.Balance(LedgerAccount.CustomerDeposit), Is.EqualTo(-1_000));
            Assert.That(ledger.Balance(LedgerAccount.Revenue("stay")), Is.EqualTo(0));
            ledger.Refund("refund:deposit", 4, "deposit:hold");
            Assert.That(ledger.BankCents, Is.EqualTo(100));
            Assert.That(ledger.Balance(LedgerAccount.CustomerDeposit), Is.EqualTo(0));

            ledger.IssueInvoice("invoice:pitch", 5, "stay", 800, 0, 0);
            ledger.PayInvoice("pay:pitch", 6, "invoice:pitch", 300, Tender.Bank);
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.Refund("refund:invoice", 7, "invoice:pitch")).Message, Does.Contain("payments"));
            ledger.Post("spend:bank", 8, new[]
            {
                new LedgerLine(LedgerAccount.Expense("grounds"), 400),
                new LedgerLine(LedgerAccount.Bank, -400)
            });
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.Refund("refund:pay", 9, "pay:pitch")).Message, Does.Contain("cannot be negative"));
            Assert.That(Find(ledger, "pay:pitch").IsReversed, Is.False);
            Assert.That(ledger.BankCents, Is.EqualTo(0));

            ledger.Post("restore:bank", 10, new[]
            {
                new LedgerLine(LedgerAccount.Bank, 400),
                new LedgerLine(LedgerAccount.Expense("grounds"), -400)
            });
            ledger.Refund("refund:pay", 11, "pay:pitch");
            Assert.That(Find(ledger, "pay:pitch").IsReversed, Is.True);
            Assert.That(Find(ledger, "refund:pay").Kind, Is.EqualTo(LedgerEntryKind.Reversal));
            Assert.That(ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(800));
            Assert.That(ledger.BankCents, Is.EqualTo(100));
            ledger.Refund("refund:invoice", 12, "invoice:pitch");
            Assert.That(Find(ledger, "invoice:pitch").IsReversed, Is.True);
            Assert.That(ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(0));
            Assert.That(ledger.Balance(LedgerAccount.Revenue("stay")), Is.EqualTo(0));

            int count = ledger.Entries.Count;
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.Refund("refund:open", 13, "opening:bank")).Message, Does.Contain("cannot be reversed"));
            Assert.That(ledger.Entries, Has.Count.EqualTo(count));
            Assert.That(Find(ledger, "opening:bank").IsReversed, Is.False);
            Assert.That(Find(ledger, "deposit:hold").IsReversed, Is.True);
            AssertBalanced(ledger);
        }

        [Test]
        public void LoanDrawRepaymentAndDepreciationDoNotMixProfitWithCash()
        {
            Ledger ledger = Open(10_000, 2);
            ledger.Post("asset:mower", 1, new[]
            {
                new LedgerLine(LedgerAccount.FixedAsset, 4_000),
                new LedgerLine(LedgerAccount.Bank, -4_000)
            });
            ledger.Post("loan:draw", 2, new[]
            {
                new LedgerLine(LedgerAccount.Bank, 3_000),
                new LedgerLine(LedgerAccount.Loan, -3_000)
            });
            ledger.Post("loan:principal", 3, new[]
            {
                new LedgerLine(LedgerAccount.Loan, 1_000),
                new LedgerLine(LedgerAccount.Bank, -1_000)
            });
            long bankBeforeDepreciation = ledger.BankCents;
            ledger.Post("asset:depreciation", 4, new[]
            {
                new LedgerLine(LedgerAccount.Expense("grounds"), 500),
                new LedgerLine(LedgerAccount.FixedAsset, -500)
            });

            Assert.That(ledger.BankCents, Is.EqualTo(8_000));
            Assert.That(ledger.BankCents, Is.EqualTo(bankBeforeDepreciation));
            Assert.That(ledger.Balance(LedgerAccount.Loan), Is.EqualTo(-2_000));
            Assert.That(ledger.Balance(LedgerAccount.FixedAsset), Is.EqualTo(3_500));
            Assert.That(ledger.Balance(LedgerAccount.Expense("grounds")), Is.EqualTo(500));
            Assert.That(ledger.Balance(LedgerAccount.Revenue("stay")), Is.EqualTo(0));
            Assert.That(ledger.Balance(LedgerAccount.Cash), Is.EqualTo(0));
            AssertBalanced(ledger);
        }

        [Test]
        public void DaysAndMonthsCloseOnlyInOrder()
        {
            Ledger ledger = Open(100, 4);
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.CloseDay(EndMinute(0) - 1)).Message, Does.Contain("last minute"));
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.CloseDay(EndMinute(1))).Message, Does.Contain("calendar order"));
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.CloseMonth(EndMinute(29))).Message, Does.Contain("last day"));

            ledger.CloseDay(EndMinute(0));
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.Post("backdated", EndMinute(0), new[]
            {
                new LedgerLine(LedgerAccount.Bank, 1),
                new LedgerLine(LedgerAccount.Loan, -1)
            })).Message, Does.Contain("already closed"));
            ledger.Post("next-day", EndMinute(0) + 1, new[]
            {
                new LedgerLine(LedgerAccount.Bank, 1),
                new LedgerLine(LedgerAccount.Loan, -1)
            });

            for (int day = 1; day <= 29; day++)
                ledger.CloseDay(EndMinute(day));
            ledger.CloseMonth(EndMinute(29));

            Assert.That(ledger.Closes, Has.Count.EqualTo(31));
            Assert.That(ledger.Closes[30].Kind, Is.EqualTo(PeriodKind.Month));
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.Post("closed-month", EndMinute(29), new[]
            {
                new LedgerLine(LedgerAccount.Bank, 1),
                new LedgerLine(LedgerAccount.Loan, -1)
            })).Message, Does.Contain("already closed"));
            ledger.Post("may", EndMinute(29) + 1, new[]
            {
                new LedgerLine(LedgerAccount.Bank, 1),
                new LedgerLine(LedgerAccount.Loan, -1)
            });
            Assert.That(ledger.BankCents, Is.EqualTo(102));
            Assert.That(ledger.Balance(LedgerAccount.Loan), Is.EqualTo(-2));
            AssertBalanced(ledger);
        }

        [Test]
        public void SettlementClosesAndRestoresTheDeposit()
        {
            Ledger ledger = Open(100_000, 3);
            ledger.ReceiveDeposit("deposit:a", 1, 10_000);
            ledger.SettleDeposit("settle:a", 1, "deposit:a", 4_000, 6_000, 1_000, "stay");

            Assert.That(Find(ledger, "settle:a").Kind, Is.EqualTo(LedgerEntryKind.Settlement));
            Assert.That(ledger.BankCents, Is.EqualTo(104_000));
            Assert.That(ledger.Balance(LedgerAccount.Revenue("stay")), Is.EqualTo(-5_000));
            Assert.That(ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(1_000));
            Assert.That(ledger.Balance(LedgerAccount.CustomerDeposit), Is.EqualTo(0));
            Assert.That(ledger.Reconcile().OpenInvoiceCents, Is.EqualTo(1_000));
            Assert.That(ledger.Reconcile().OpenDepositCents, Is.EqualTo(0));
            AssertBalanced(ledger);

            ledger.Refund("refund:settle", 1, "settle:a");
            Assert.That(ledger.BankCents, Is.EqualTo(110_000));
            Assert.That(ledger.Balance(LedgerAccount.Revenue("stay")), Is.EqualTo(0));
            Assert.That(ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(0));
            Assert.That(ledger.Balance(LedgerAccount.CustomerDeposit), Is.EqualTo(-10_000));
            Assert.That(ledger.Reconcile().OpenDepositCents, Is.EqualTo(10_000));
            Assert.That(ledger.Reconcile().OpenInvoiceCents, Is.EqualTo(0));
            AssertBalanced(ledger);

            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.SettleDeposit("settle:a", 1, "deposit:a", -1, 0, 0, "stay")).Message,
                Does.Contain("already exists"));
            Assert.That(Assert.Throws<InvalidDataException>(() => ledger.SettleDeposit("settle:over", 1, "deposit:a", 6_000, 5_000, 0, "stay")).Message,
                Does.Contain("open deposit"));

            ledger.SettleDeposit("settle:part", 2, "deposit:a", 0, 3_000, 0, "stay");
            Assert.That(ledger.BankCents, Is.EqualTo(107_000));
            Assert.That(ledger.Balance(LedgerAccount.CustomerDeposit), Is.EqualTo(-7_000));
            Assert.That(ledger.Balance(LedgerAccount.Revenue("stay")), Is.EqualTo(0));
            Assert.That(ledger.Reconcile().OpenDepositCents, Is.EqualTo(7_000));
            AssertBalanced(ledger);
        }

        [Test]
        public void MissingCareerIsRejected()
        {
            Assert.Throws<ArgumentNullException>(() => Ledger.Open(null));
        }

        private static Ledger Open(long bankCents, ulong seed)
        {
            var scenario = new CareerScenario(1, "career", Epoch, new Lease("meadow-county", 1, 0),
                new StandardTariff(0, 0, 0, 0, 0, new SeasonBasisPoints(0, 0, 0, 0)),
                Array.Empty<ScenarioParcel>(), Array.Empty<ScenarioSupply>(),
                new[] { new OpeningEntry(1, OpeningKind.Bank, 0, bankCents) });
            return Ledger.Open(scenario.Open(seed, new ContentCatalog(1, Array.Empty<ContentDefinition>())));
        }

        private static long EndMinute(int dayIndex)
        {
            DateTime stamp = Epoch.Date.AddDays(dayIndex).AddHours(23).AddMinutes(59);
            return (stamp.Ticks - Epoch.Ticks) / TimeSpan.TicksPerMinute;
        }

        private static InvalidDataException Reject(Ledger ledger, string eventId, IReadOnlyList<LedgerLine> lines) =>
            Assert.Throws<InvalidDataException>(() => ledger.Post(eventId, 1, lines));

        private static LedgerLine[] NineLines() => new[]
        {
            new LedgerLine(LedgerAccount.Bank, 1),
            new LedgerLine(LedgerAccount.Cash, 1),
            new LedgerLine(LedgerAccount.Inventory, 1),
            new LedgerLine(LedgerAccount.FixedAsset, 1),
            new LedgerLine(LedgerAccount.Loan, -1),
            new LedgerLine(LedgerAccount.Payable, -1),
            new LedgerLine(LedgerAccount.Revenue("stay"), -1),
            new LedgerLine(LedgerAccount.Revenue("shop"), -1),
            new LedgerLine(LedgerAccount.Expense("grounds"), 1)
        };

        private static LedgerEntry Find(Ledger ledger, string eventId)
        {
            foreach (LedgerEntry entry in ledger.Entries)
            {
                if (entry.EventId == eventId)
                    return entry;
            }

            Assert.Fail("Missing ledger event " + eventId);
            return null;
        }

        private static void AssertBalanced(Ledger ledger)
        {
            foreach (LedgerEntry entry in ledger.Entries)
            {
                long sum = 0;
                foreach (LedgerLine line in entry.Lines)
                    sum = checked(sum + line.AmountCents);
                Assert.That(sum, Is.EqualTo(0), entry.EventId);
            }

            LedgerReconciliation report = ledger.Reconcile();
            Assert.That(report.Matches, Is.True, ledger.Hash);
            Assert.That(report.TrialBalanceCents, Is.EqualTo(0));
        }
    }
}
