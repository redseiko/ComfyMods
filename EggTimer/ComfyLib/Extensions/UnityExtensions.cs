namespace ComfyLib;

using UnityEngine;

public static class ComponentExtensions {
  public static T GetOrAddComponent<T>(this Component component) where T : Component {
    return component.gameObject.TryGetComponent(out T existingComponent)
        ? existingComponent
        : component.gameObject.AddComponent<T>();
  }

  public static bool TryGetComponentInChildren<T>(
      this Component parentComponent, out T component) where T : Component {
    component = parentComponent.GetComponentInChildren<T>();
    return component;
  }

  public static bool TryGetComponentInChildren<T>(
      this GameObject gameObject, out T component) where T : Component {
    component = gameObject.GetComponentInChildren<T>();
    return component;
  }

  public static bool TryGetComponentInParent<T>(
      this Component childComponent, out T component) where T : Component {
    component = childComponent.GetComponentInParent<T>();
    return component;
  }

  public static bool TryGetComponentInParent<T>(
      this GameObject gameObject, out T component) where T : Component {
    component = gameObject.GetComponentInParent<T>();
    return component;
  }
}

public static class GameObjectExtensions {
  public static T GetOrAddComponent<T>(this GameObject gameObject) where T : Component {
    return gameObject.TryGetComponent(out T existingComponent)
        ? existingComponent
        : gameObject.AddComponent<T>();
  }
}

public static class ObjectExtensions {
  public static T Ref<T>(this T unityObject) where T : Object {
    return unityObject ? unityObject : null;
  }

  public static T SetName<T>(this T unityObject, string name) where T : Object {
    unityObject.name = name;
    return unityObject;
  }
}
