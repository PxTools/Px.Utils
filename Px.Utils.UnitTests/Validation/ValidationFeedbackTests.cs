using System.Collections.Concurrent;
using Px.Utils.Validation;

namespace Px.Utils.UnitTests.Validation
{
    [TestClass]
    public class ValidationFeedbackTests
    {
        [TestMethod]
        public void AddAndAddRangeConcurrentCallsRetainEveryItem()
        {
            ValidationFeedback feedback = [];
            ValidationFeedbackKey key = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.DataValidationFeedbackInvalidChar);
            ValidationFeedbackValue value = new("file.px");
            ConcurrentDictionary<ValidationFeedbackKey, List<ValidationFeedbackValue>> source = new();
            source[key] = [value];

            Parallel.For(0, 1000, index =>
            {
                if (index % 2 == 0)
                {
                    feedback.Add(new(key, value));
                }
                else
                {
                    feedback.AddRange(source);
                }
            });

            Assert.HasCount(1000, feedback[key]);
        }

        [TestMethod]
        public async Task AddAndAddRangeExternalLockDoesNotBlockFeedbackMethods()
        {
            ValidationFeedback feedback = [];
            ValidationFeedbackKey key = new(ValidationFeedbackLevel.Error, ValidationFeedbackRule.DataValidationFeedbackInvalidChar);
            ConcurrentDictionary<ValidationFeedbackKey, List<ValidationFeedbackValue>> source = new();
            source[key] = [new("file.px")];
            using ManualResetEventSlim completed = new();
            Task addTask;
            bool finishedWhileLocked;
            lock (feedback)
            {
                addTask = Task.Run(() =>
                {
                    feedback.Add(new(key, new("file.px")));
                    feedback.AddRange(source);
                    completed.Set();
                });
                finishedWhileLocked = completed.Wait(TimeSpan.FromSeconds(5));
            }

            await addTask;
            Assert.IsTrue(finishedWhileLocked);
            Assert.HasCount(2, feedback[key]);
        }
    }
}
