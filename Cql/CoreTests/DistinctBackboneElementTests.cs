using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Hl7.Cql.Abstractions;
using Hl7.Cql.Fhir;
using Hl7.Cql.Primitives;
using Hl7.Cql.Runtime;
using Hl7.Fhir.Model;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests
{
    [TestClass]
    public class DistinctBackboneElementTests
    {
        public class EobItemTuple : TupleBaseType
        {
            public ExplanationOfBenefit? eob { get; set; }
            public ExplanationOfBenefit.ItemComponent? item { get; set; }
        }

        private static CqlContext GetNewContext() => FhirCqlContext.WithDataSource();

        private static ExplanationOfBenefit NewEob(string id, params int[] sequences) => new()
        {
            Id = id,
            Item = sequences.Select(s => new ExplanationOfBenefit.ItemComponent { Sequence = s }).ToList(),
        };

        [TestMethod]
        public void Distinct_SameEobDifferentItems_KeepsAll()
        {
            var ctx = GetNewContext();
            var eob = NewEob("eob-1", 1, 2);
            var tuples = eob.Item.Select(i => new EobItemTuple { eob = eob, item = i }).ToList();

            var result = ctx.Operators.ListDistinct(tuples)!.ToList();

            result.Should().HaveCount(2);
        }

        [TestMethod]
        public void Distinct_SameEobEqualItems_RemovesDuplicate()
        {
            var ctx = GetNewContext();
            var eob = NewEob("eob-1", 1);
            var tuples = new[]
            {
                new EobItemTuple { eob = eob, item = new ExplanationOfBenefit.ItemComponent { Sequence = 1 } },
                new EobItemTuple { eob = eob, item = new ExplanationOfBenefit.ItemComponent { Sequence = 1 } },
            };

            var result = ctx.Operators.ListDistinct(tuples)!.ToList();

            result.Should().HaveCount(1);
        }

        private static Claim.ItemComponent NewClaimItem(int sequence, string code, decimal net, bool withCurrency) => new()
        {
            Sequence = sequence,
            ProductOrService = new CodeableConcept("http://example.org/cs", code),
            Net = new Money { Value = net, Currency = withCurrency ? Money.Currencies.USD : null },
        };

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void Distinct_ClaimItems_IdenticalContentFromDifferentClaims_Collapses(bool withCurrency)
        {
            var ctx = GetNewContext();
            var claim1 = new Claim { Id = "c1", Item = [NewClaimItem(1, "A", 10m, withCurrency)] };
            var claim2 = new Claim { Id = "c2", Item = [NewClaimItem(1, "A", 10m, withCurrency)] };
            var other = NewClaimItem(2, "B", 20m, withCurrency);

            var result = ctx.Operators.ListDistinct<Claim.ItemComponent>([claim1.Item[0], claim2.Item[0], other])!.ToList();

            System.Console.WriteLine($"Distinct count (currency={withCurrency}): {result.Count}");
            result.Should().HaveCount(2);
        }

        [TestMethod]
        public void Distinct_ClaimItems_DifferentSequence_DoesNotCollapse()
        {
            var ctx = GetNewContext();
            var result = ctx.Operators.ListDistinct<Claim.ItemComponent>(
                [NewClaimItem(1, "A", 10m, false), NewClaimItem(2, "A", 10m, false), NewClaimItem(3, "B", 20m, false)])!.ToList();

            result.Should().HaveCount(3);
        }
    }
}
