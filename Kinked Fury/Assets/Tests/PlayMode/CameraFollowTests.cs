using System.Collections;
using System.Reflection;
using KinkedFury.Cameras;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace KinkedFury.Tests
{
    /// <summary>The real CameraFollow component with a moving target: dead zone, easing, bounds and pausing.</summary>
    public class CameraFollowTests
    {
        private GameObject root;
        private Transform target;
        private Camera cam;
        private CameraFollow follow;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Test Root");
            target = new GameObject("Target").transform;
            target.SetParent(root.transform);

            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(root.transform);
            cameraObject.transform.position = new Vector3(0f, 4f, -10f);
            cam = cameraObject.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9f;
            cam.aspect = 16f / 9f; // half-view 16 wide, 9 tall
            follow = cameraObject.AddComponent<CameraFollow>();
            Set("target", target);
            Set("followSpeed", 20f);
            Set("deadZoneHalfSize", new Vector2(1.5f, 3.5f));
            Set("useBounds", false);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Object.DestroyImmediate(root);
        }

        private void Set(string field, object value)
        {
            typeof(CameraFollow).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(follow, value);
        }

        [UnityTest]
        public IEnumerator OnStart_TheCameraJumpsStraightToTheTarget()
        {
            target.position = new Vector3(7f, 3f, 0f);
            follow.JumpToTarget();
            yield return null;

            Assert.AreEqual(7f, cam.transform.position.x, 1e-3f);
            Assert.AreEqual(3f, cam.transform.position.y, 1e-3f);
            Assert.AreEqual(-10f, cam.transform.position.z, "the camera's depth must not change");
        }

        [UnityTest]
        public IEnumerator TargetMovingInsideTheDeadZone_DoesNotMoveTheCamera()
        {
            target.position = new Vector3(0f, 4f, 0f);
            follow.JumpToTarget();
            yield return null;

            target.position = new Vector3(1.2f, 6f, 0f); // within 1.5 across and 3.5 up
            yield return new WaitForSeconds(0.3f);

            Assert.AreEqual(0f, cam.transform.position.x, 1e-3f);
            Assert.AreEqual(4f, cam.transform.position.y, 1e-3f);
        }

        [UnityTest]
        public IEnumerator TargetLeavingTheDeadZone_TheCameraCatchesUpToItsEdge()
        {
            target.position = new Vector3(0f, 4f, 0f);
            follow.JumpToTarget();
            yield return null;

            target.position = new Vector3(10f, 4f, 0f);
            yield return new WaitForSeconds(1f);

            // The camera settles with the target on the dead zone's edge: 10 - 1.5.
            Assert.AreEqual(8.5f, cam.transform.position.x, 0.05f);
        }

        [UnityTest]
        public IEnumerator TheCamera_EasesInRatherThanSnappingToTheNewPosition()
        {
            Set("followSpeed", 3f);
            target.position = new Vector3(0f, 4f, 0f);
            follow.JumpToTarget();
            yield return null;

            target.position = new Vector3(12f, 4f, 0f);
            yield return null;
            yield return null;

            float soon = cam.transform.position.x;
            Assert.Greater(soon, 0f, "it has started to move");
            Assert.Less(soon, 10.5f, "but it has not teleported to the goal");
        }

        [UnityTest]
        public IEnumerator TheView_NeverLeavesTheBounds()
        {
            Set("useBounds", true);
            Set("boundsMin", new Vector2(-20f, -5f));
            Set("boundsMax", new Vector2(20f, 40f));
            target.position = new Vector3(100f, 4f, 0f);
            follow.JumpToTarget();
            yield return new WaitForSeconds(0.3f);

            // 16 units either side of the camera, so the centre may go no further than 20 - 16.
            Assert.AreEqual(4f, cam.transform.position.x, 1e-3f);

            target.position = new Vector3(-100f, 4f, 0f);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(-4f, cam.transform.position.x, 0.05f);
        }

        [UnityTest]
        public IEnumerator WhilePaused_TheCameraHoldsStill()
        {
            target.position = new Vector3(0f, 4f, 0f);
            follow.JumpToTarget();
            yield return null;

            Time.timeScale = 0f;
            yield return null; // the pause takes effect from the next frame's delta time
            target.position = new Vector3(15f, 4f, 0f);
            yield return new WaitForSecondsRealtime(0.3f);

            Assert.AreEqual(0f, cam.transform.position.x, 1e-3f, "no easing happens while time is paused");
        }

        [UnityTest]
        public IEnumerator WithoutATarget_NothingBreaksAndTheCameraStays()
        {
            follow.Target = null;
            Vector3 before = cam.transform.position;
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(before, cam.transform.position);
        }
    }
}
