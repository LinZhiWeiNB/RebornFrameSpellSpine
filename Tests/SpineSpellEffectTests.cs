using System.Collections.Generic;
using Google.Protobuf;
using NUnit.Framework;
using Unity.Entities;

namespace RebornFrame.Spell.Spine.Tests
{
    public class SpineSpellEffectTests
    {
        SpellStartup _startup;
        World _world;

        [TearDown]
        public void TearDown()
        {
            _startup?.Dispose();
            if (_world is { IsCreated: true }) _world.Dispose();
            SpellPresentation.Reset();
        }

        [Test]
        public void LaterGroup_WinsUntilItWithdraws()
        {
            var setup = SpineSetup.Parse(
                "v1\n" +
                "group\tg1\t正面\n" +
                "group\tg2\t背面\n" +
                "slot\tbody\t身体\ta\n" +
                "skin\tbody\ta\t甲\n" +
                "tex\tbody\ta\tg1\tfront\n" +
                "tex\tbody\ta\tg2\tback\n");
            var ledger = new SpineEffectLedger();
            var worn = new List<string>();
            var front = new object();
            var back = new object();
            ledger.PresentGroup(front, 0.2f, "正面");
            ledger.PresentGroup(back, 0.8f, "背面");
            ledger.WriteSkins("g1", setup, "", worn);
            CollectionAssert.AreEqual(new[] { "back" }, worn);

            Assert.IsTrue(ledger.Withdraw(back));
            ledger.WriteSkins("g1", setup, "", worn);
            CollectionAssert.AreEqual(new[] { "front" }, worn);
        }

        [Test]
        public void Skin_ReplacesOnePart()
        {
            var setup = SpineSetup.Parse(
                "v1\n" +
                "group\tg1\t正面\n" +
                "slot\tbody\t身体\ta\n" +
                "slot\thead\t头\tb\n" +
                "skin\tbody\ta\t甲\n" +
                "skin\thead\tb\t盔\n" +
                "tex\tbody\ta\tg1\tbody/a\n" +
                "tex\thead\tb\tg1\thead/b\n");
            var ledger = new SpineEffectLedger();
            var worn = new List<string>();
            ledger.PresentSkin(new object(), 0.4f, "头", "custom/head");
            ledger.WriteSkins("g1", setup, "", worn);
            CollectionAssert.AreEqual(new[] { "body/a", "custom/head" }, worn);
        }

        [Test]
        public void Play_PresentsTheGroupOnTheBoundSkeleton()
        {
            var skeleton = new AppearanceSkeleton();
            SpineSpellTracks.Bind(1, skeleton);
            SpineSpellTracks.EnsureRegistered();
            SpellPresentation.SetFrameDuration(0.1f);

            _world = new World(nameof(Play_PresentsTheGroupOnTheBoundSkeleton));
            _startup = new SpellStartup();
            var spell = SpellId.Combine(1, 3);
            var data = new SpellModuleData
            {
                Spells =
                {
                    new SpellData
                    {
                        Id = spell.Value,
                        Activation = (int)SpellActivation.Passive,
                        PresentationTracks =
                        {
                            new SpellPresentationTrack
                            {
                                TypeId = SpineSpellEffects.ChangeGroup.Value,
                                Parameters = new SpineChangeGroupEffect { GroupName = "背面" }.ToByteString()
                            },
                            new SpellPresentationTrack
                            {
                                TypeId = SpineSpellEffects.ChangeSkin.Value,
                                StartSeconds = 0,
                                Parameters = new SpineChangeSkinEffect { Part = "头", SkinName = "盔" }.ToByteString()
                            }
                        }
                    }
                }
            };
            _startup.AddModuleData(data);
            _startup.Start(_world);
            _startup.InitializeUnit(_world.EntityManager.CreateEntity(), 1);
            Assert.IsTrue(SpellAccess.TryGrant(_world.EntityManager, spell, 1));
            _startup.Tick(0);

            Assert.AreEqual("背面", skeleton.Group);
            Assert.AreEqual("头", skeleton.Part);
            Assert.AreEqual("盔", skeleton.Skin);
        }

        sealed class AppearanceSkeleton : ISpineSpellSkeleton, ISpineSpellAppearance
        {
            public string Group = "";
            public string Part = "";
            public string Skin = "";

            public void Play(string animationName, int trackIndex, bool loop)
            {
            }

            public void Stop(int trackIndex)
            {
            }

            public void Show(string animationName, int trackIndex, bool loop, float time, bool play)
            {
            }

            public void PresentGroup(object owner, float startSeconds, string groupName)
            {
                Group = groupName;
            }

            public void PresentSkin(object owner, float startSeconds, string part, string skinName)
            {
                Part = part;
                Skin = skinName;
            }

            public void Withdraw(object owner)
            {
            }

            public void Listen(System.Action refresh)
            {
            }

            public void Unlisten(System.Action refresh)
            {
            }
        }
    }
}
