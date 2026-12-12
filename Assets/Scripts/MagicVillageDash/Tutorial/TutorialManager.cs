using ErccDev.Foundation.Core.Tutorial;
using UnityEngine;

namespace MagicVillageDash.Tutorial
{
    /// <summary>
    /// Trigger-gated tutorial (each step starts on <see cref="TutorialRunnerBase.NextStep"/>) that freezes
    /// the game only while a step is active.
    /// </summary>
    public class TutorialManager : TutorialRunnerBase
    {
        protected override void Awake()
        {
            base.Awake();
            ui ??= FindAnyObjectByType<TutorialOverlayUI>(FindObjectsInactive.Exclude);
        }

        protected override void StartStep()
        {
            base.StartStep();
            if (currentStep != null) Time.timeScale = 0f; // Pause game during a tutorial step
        }

        protected override void Update()
        {
            var before = currentStep;
            base.Update();
            // Step completed and no other one started (gated: waiting for the next trigger) -> resume
            if (before != null && currentStep == null) Time.timeScale = 1f;
        }

        protected override void EndTutorial()
        {
            Time.timeScale = 1f; // before OnTutorialEnded so listeners already see the game running
            base.EndTutorial();
        }
    }
}
