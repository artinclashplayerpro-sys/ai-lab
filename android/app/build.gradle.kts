plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

android {
    namespace = "com.rahvpn.app"
    compileSdk = 34
    defaultConfig {
        applicationId = "com.rahvpn.app"
        minSdk = 24
        targetSdk = 34
        versionCode = 92
        versionName = "0.9.2"
        ndk { abiFilters += listOf("arm64-v8a", "armeabi-v7a", "x86_64") }
    }
    signingConfigs {
        create("rel") {
            storeFile = file(System.getenv("RAH_KEYSTORE") ?: "../keystore/rahvpn-test.jks")
            storePassword = "rahvpn-test"
            keyAlias = "rahvpn"
            keyPassword = "rahvpn-test"
        }
    }
    buildTypes {
        release {
            isMinifyEnabled = false
            signingConfig = signingConfigs.getByName("rel")
        }
    }
    // libaether.so is really an executable: it must be extracted to nativeLibraryDir to be runnable
    packaging { jniLibs { useLegacyPackaging = true; keepDebugSymbols += "**/libaether.so" } }
    compileOptions { sourceCompatibility = JavaVersion.VERSION_17; targetCompatibility = JavaVersion.VERSION_17 }
    kotlinOptions { jvmTarget = "17" }
    lint { checkReleaseBuilds = false; abortOnError = false }
}
