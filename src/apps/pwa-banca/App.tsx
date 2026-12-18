import React from 'react';
import { StatusBar } from 'expo-status-bar';
import { SafeAreaProvider } from 'react-native-safe-area-context';
import { NavegadorPrincipal } from './src/core/navegacion';

export default function App() {
  return (
    <SafeAreaProvider>
      <StatusBar style="auto" />
      <NavegadorPrincipal />
    </SafeAreaProvider>
  );
}
