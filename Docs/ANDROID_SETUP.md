# Android prototype setup

1. Install Unity Hub and a Unity 6 editor with Android Build Support, Android SDK & NDK Tools, and OpenJDK.
2. Create a **3D (URP)** project in Unity.
3. Copy the `Assets` folder from this repository into the Unity project.
4. Create a Capsule named Player and add a CharacterController and ThirdPersonPlayer component.
5. Add a Camera with FollowCamera and assign the Player as its Target.
6. Assign the Camera transform to the Player component's Camera Transform field.
7. For touch controls, add Unity's Input System and a mobile joystick/UI. The current movement script uses the legacy Input Manager for the first desktop/editor prototype and needs a touch-input adapter before phone playtesting.
8. Set Android as the build platform and test on a real device.

This repository currently contains starter scripts and setup notes, not a finished Unity project or APK. Unity project settings and the exact editor version should be committed after the project is created in Unity.
