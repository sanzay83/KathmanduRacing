using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PilotTests
{
    [UnityTest]
    public IEnumerator PilotLoadsAndCarRespondsToThrottle()
    {
        yield return SceneManager.LoadSceneAsync("NagPokhari");
        yield return null;
        var car = Object.FindObjectOfType<PilotCar>();
        Assert.IsNotNull(car);
        Assert.AreEqual(4, car.GetComponentsInChildren<WheelCollider>().Length);
        Assert.IsNotNull(Camera.main);
        Assert.IsNotEmpty(Object.FindObjectsOfType<RoadSurface>());
        Assert.IsNotEmpty(Object.FindObjectsOfType<TerrainTile>());
        var street = Object.FindObjectOfType<ShopStreet>();
        Assert.IsNotNull(street);
        var houses = street.GetComponentsInChildren<LODGroup>();
        Assert.IsNotEmpty(houses);
        foreach (var house in houses)
        {
            Assert.AreEqual(4, house.lodCount);
            Assert.IsNotNull(house.GetComponentInChildren<BoxCollider>());
            Assert.IsNotNull(house.GetLODs()[0].renderers[0].sharedMaterial.mainTexture);
        }
        var batches = street.GetComponentsInChildren<MeshCollider>();
        Assert.IsNotEmpty(batches);
        foreach (var collider in batches)
        {
            var batch = collider.GetComponent<MeshFilter>();
            Assert.AreEqual(1, batch.sharedMesh.subMeshCount);
            Assert.AreEqual(batch.sharedMesh.vertexCount, batch.sharedMesh.colors32.Length);
            Assert.Less(collider.sharedMesh.vertexCount, batch.sharedMesh.vertexCount);
        }
        for (int i=0; i<50; i++) yield return new WaitForFixedUpdate();
        Assert.IsTrue(System.Array.Exists(car.GetComponentsInChildren<WheelCollider>(), w => w.isGrounded));
        Vector3 origin = car.Body.position;
        car.Driving = true;
        for (int i=0; i<50; i++) yield return new WaitForFixedUpdate();
        Assert.Greater(Vector3.Dot(car.Body.position-origin,car.transform.forward),0.3f);
    }
}
