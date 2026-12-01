using System;
using System.Linq;
using FluentAssertions;
using Hl7.Cql.Fhir;
using Hl7.Cql.Primitives;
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

        private static ExplanationOfBenefit NewEob(string id, params int[] sequences) => new()
        {
            Id = id,
            Item = sequences.Select(s => new ExplanationOfBenefit.ItemComponent { Sequence = s }).ToList(),
        };

        private static Claim.ItemComponent NewClaimItem(int sequence, string code, decimal net) => new()
        {
            Sequence = sequence,
            ProductOrService = new CodeableConcept("http://example.org/cs", code),
            Net = new Money { Value = net },
        };

        [TestMethod]
        public void Distinct_SameEobDifferentItems_KeepsAll()
        {
            var ctx = FhirCqlContext.WithDataSource();
            var eob = NewEob("eob-1", 1, 2);
            var tuples = eob.Item.Select(i => new EobItemTuple { eob = eob, item = i }).ToList();

            var result = ctx.Operators.ListDistinct(tuples)!.ToList();

            result.Should().HaveCount(2);
        }

        [TestMethod]
        public void Distinct_ClaimItems_IdenticalContentFromDifferentClaims_Collapses()
        {
            var ctx = FhirCqlContext.WithDataSource();
            var claim1 = new Claim { Id = "c1", Item = [NewClaimItem(1, "A", 10m)] };
            var claim2 = new Claim { Id = "c2", Item = [NewClaimItem(1, "A", 10m)] };
            var other = NewClaimItem(2, "B", 20m);

            var result = ctx.Operators.ListDistinct<Claim.ItemComponent>([claim1.Item[0], claim2.Item[0], other])!.ToList();

            Console.WriteLine($"Distinct count (identical content, different claims + 1 other): {result.Count}");
            result.Should().HaveCount(2);
        }

        [TestMethod]
        public void Distinct_ClaimItems_DifferentSequence_DoesNotCollapse()
        {
            var ctx = FhirCqlContext.WithDataSource();
            var a = NewClaimItem(1, "A", 10m);
            var aDifferentSequence = NewClaimItem(2, "A", 10m);
            var other = NewClaimItem(3, "B", 20m);

            var result = ctx.Operators.ListDistinct<Claim.ItemComponent>([a, aDifferentSequence, other])!.ToList();

            Console.WriteLine($"Distinct count (same content, different sequence + 1 other): {result.Count}");
            result.Should().HaveCount(3);
        }
    }
}
